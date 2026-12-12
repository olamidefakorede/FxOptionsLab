# FxOptionsLab: Design

Technical design for the requirements in `requirement.md`. Requirement IDs (FR-x, NFR-x) are referenced throughout.

**Revision note (2026-12-12):** sections 2, 3.1, 3.3, 12 and 13 were updated to match what has been implemented so far (Phase 0 and tasks 1.1 to 1.4): target framework .NET 10, the final shape of `Currency`, `CurrencyPair`, `Money`, `Tenor` and `Result<T>`, and decisions D-9 to D-13.

## 1. Architecture overview

A modular monolith: separate projects with strict dependency direction, hosted in a single ASP.NET Core process for v1. Each module sits behind an interface so it could be split into services later.

```mermaid
flowchart LR
    subgraph Host[FxLab.Api host]
        API[RFQ API + Streaming Hub]
        RFQ[RFQ Service / State Machine]
        RISK[Risk Service]
    end
    SIM[Market Data Simulator] --> DIST[Market Data Distributor]
    DIST --> RFQ
    DIST --> CACHE[(Snapshot Cache)]
    PRICE[Pricing Engine] --> RFQ
    VOL[Vol Surface + Curves] --> PRICE
    CACHE --> PRICE
    API --> RFQ
    RFQ --> REPO[(Persistence: EF Core)]
    RISK --> REPO
    CLIENT[Console Client] --> API
```

### Dependency rules

```
Domain  <-  Pricing  <-  MarketData  <-  Application  <-  Api
                                             ^
                                        Persistence
```

- `Domain` depends on nothing.
- `Pricing` depends only on `Domain`.
- `Application` (RFQ and risk logic) depends on `Domain`, `Pricing`, `MarketData` abstractions.
- `Persistence` and `Api` are outer layers and depend inwards.
- Enforced by an architecture test (see section 11).

## 2. Solution layout

```
FxOptionsLab/
├─ src/
│  ├─ FxLab.Domain/            # value types, instruments, RFQ model, Result<T>
│  ├─ FxLab.Pricing/           # GK pricer, Greeks, vol surface, curves
│  ├─ FxLab.MarketData/        # simulator, distributor, snapshot cache
│  ├─ FxLab.Application/       # RFQ service, state machine, risk aggregation
│  ├─ FxLab.Persistence/       # EF Core DbContext, repositories, migrations
│  ├─ FxLab.Api/               # ASP.NET Core host, endpoints, streaming hub
│  └─ FxLab.ConsoleClient/     # demo client
├─ tests/
│  ├─ FxLab.Domain.Tests/
│  ├─ FxLab.Pricing.Tests/
│  ├─ FxLab.MarketData.Tests/
│  ├─ FxLab.Application.Tests/
│  ├─ FxLab.Api.IntegrationTests/
│  └─ FxLab.Architecture.Tests/
├─ benchmarks/
│  └─ FxLab.Benchmarks/
├─ docs/
│  ├─ requirement.md
│  ├─ design.md
│  ├─ tasks.md
│  └─ adr/                     # architecture decision records (0000-template.md)
├─ .github/workflows/ci.yml    # restore, build, format check, test, coverage
├─ Directory.Build.props       # shared settings: net10.0, nullable, warnings-as-errors
├─ Directory.Packages.props    # central NuGet package versions
├─ .editorconfig
├─ .gitignore
├─ LICENSE                     # MIT
├─ README.md
└─ FxOptionsLab.sln            # (or .slnx, depending on SDK version)
```

Projects are created just in time, at the start of the phase that needs them. At the end of Phase 1 only `FxLab.Domain` and `FxLab.Domain.Tests` exist.

## 3. Domain model (`FxLab.Domain`)

### 3.1 Core value types

```csharp
// Validated against an allow-list; Code is always trimmed and upper-case.
public readonly record struct Currency
{
    public string Code { get; }
    public Currency(string code);                                 // ArgumentNullException / ArgumentException
    public static bool TryParse(string? code, out Currency currency);
}

public readonly record struct CurrencyPair(Currency Base, Currency Quote)
{
    public static CurrencyPair Parse(string text);                // "EURUSD"; throws FormatException
    public static bool TryParse(string? text, out CurrencyPair pair);
    // TryParse is false when: not 6 characters, unsupported currency, or Base == Quote
    public override string ToString() => $"{Base.Code}{Quote.Code}";
}

public readonly record struct Money(decimal Amount, Currency Currency)
{
    public static Money operator +(Money left, Money right);      // InvalidOperationException on currency mismatch
    public static Money operator -(Money left, Money right);
    public static Money operator *(Money money, decimal factor);
    public static Money operator *(decimal factor, Money money);
}

public readonly record struct Tenor : IComparable<Tenor>
{
    public int Days { get; }                                      // always > 0
    public Tenor(int days);                                       // ArgumentOutOfRangeException
    public static Tenor Parse(string text);                       // "1W", "3M", ...; throws FormatException
    public static bool TryParse(string? text, out Tenor tenor);
    public int CompareTo(Tenor other);
    // <, >, <=, >= operators; ToString() => $"{Days}D"
}

public enum OptionType { Call, Put }
public enum Direction  { Buy, Sell }
```

Conventions:

- **Text parsing:** every type parsed from text offers `TryParse` (never throws) and `Parse` (throws `FormatException`, built on `TryParse`). See D-10.
- **Tenor labels:** `D` = 1 day, `W` = 7, `M` = 30, `Y` = 365. This is a bucketing approximation for vol and rate lookups, not calendar arithmetic. See D-13.
- **Money arithmetic:** mixing currencies is a programmer error, so it throws. See D-11.

Known limitations (accepted for now):

- Structs always have a parameterless default, so `default(Currency).Code` is `null` and `default(Tenor).Days` is `0`; constructor validation can be bypassed this way.
- The positional constructor `new CurrencyPair(usd, usd)` is public and does not reject equal currencies; only `Parse` and `TryParse` do. A validating factory returning `Result<CurrencyPair>` is a candidate follow-up.

### 3.2 Instruments

```csharp
public interface IOption
{
    CurrencyPair Pair { get; }
    OptionType Type { get; }
    decimal Strike { get; }
    DateTimeOffset Expiry { get; }
    Money Notional { get; }              // in base currency
    Direction Direction { get; }
}

public sealed record VanillaOption(...) : IOption;               // validated in a factory
// Stretch: public sealed record BarrierOption(..., BarrierKind Kind, decimal Barrier) : IOption;
```

Creation goes through `VanillaOption.Create(...)`, which returns `Result<VanillaOption>` so validation failures are values, not exceptions, at system boundaries.

### 3.3 Result type

```csharp
public readonly struct Result<T>
{
    public bool IsSuccess { get; }
    public bool IsFailure { get; }
    public T Value { get; }          // InvalidOperationException if the result is a failure
    public Error Error { get; }      // InvalidOperationException if the result is a success

    public static Result<T> Success(T value);
    public static Result<T> Failure(Error error);        // ArgumentNullException if error is null

    public TOut Match<TOut>(Func<T, TOut> onSuccess, Func<Error, TOut> onFailure);
}

public static class ResultExtensions
{
    public static Result<TOut> Map<T, TOut>(this Result<T> result, Func<T, TOut> map);
    public static Result<TOut> Bind<T, TOut>(this Result<T> result, Func<T, Result<TOut>> bind);
}

public sealed record Error(string Code, string Message, string? Field = null);

public readonly record struct Unit { public static Unit Value => default; }   // "no value" for Result<Unit>
```

Design notes:

- Constructors are private, so a `Result<T>` can only be created through `Success` or `Failure`.
- `default(Result<T>)` counts as a **failure** with the error code `result.uninitialised`, never as a success (see D-9).
- `Map` transforms a success value with a function that cannot fail; `Bind` chains a step that can itself fail. Both skip the function and pass the error through when the result is already a failure.
- `Match` is the safe way to read a result, because it forces the caller to handle both outcomes.

Policy: **exceptions for programmer errors and truly exceptional conditions; `Result<T>` for expected business validation.**

### 3.4 RFQ model

```csharp
public enum RfqState { Requested, Quoted, Accepted, Rejected, Expired, Cancelled }

public sealed class Rfq                       // entity with identity and behaviour
{
    public Guid Id { get; }
    public string ClientRef { get; }
    public IOption Option { get; }
    public RfqState State { get; private set; }
    public Quote? LatestQuote { get; private set; }
    public Result<Unit> ApplyQuote(Quote q, DateTimeOffset now);
    public Result<Trade> Accept(Guid quoteId, DateTimeOffset now);
    public Result<Unit> Reject();
    public Result<Unit> Expire(DateTimeOffset now);
}

public sealed record Quote(Guid Id, Guid RfqId, long Sequence, decimal Premium,
                           Greeks Greeks, DateTimeOffset ValidUntil);
public sealed record Greeks(decimal Delta, decimal Gamma, decimal Vega, decimal Theta);
public sealed record Trade(Guid Id, Guid RfqId, IOption Option, decimal Premium,
                           Greeks GreeksAtExecution, DateTimeOffset ExecutedAt);
```

### 3.5 State machine

```mermaid
stateDiagram-v2
    [*] --> Requested
    Requested --> Quoted: first quote
    Quoted --> Quoted: refresh quote
    Quoted --> Accepted: accept (quote valid)
    Quoted --> Rejected: client reject
    Quoted --> Expired: validity/timeout elapsed
    Requested --> Cancelled: client cancel
    Quoted --> Cancelled: client cancel
    Accepted --> [*]
    Rejected --> [*]
    Expired --> [*]
    Cancelled --> [*]
```

Transitions live in `Rfq` and are expressed with a `switch` expression over `(State, Command)`. Illegal transitions return `Result` failures (FR-13).

## 4. Pricing (`FxLab.Pricing`)

### 4.1 Model: Garman-Kohlhagen

With spot `S`, strike `K`, time to expiry `T` (years, ACT/365), domestic rate `rd`, foreign rate `rf`, vol `σ`:

```
d1 = [ ln(S/K) + (rd - rf + σ²/2)·T ] / (σ·√T)
d2 = d1 - σ·√T

Call = S·e^(-rf·T)·N(d1) - K·e^(-rd·T)·N(d2)
Put  = K·e^(-rd·T)·N(-d2) - S·e^(-rf·T)·N(-d1)

Delta(call) =  e^(-rf·T)·N(d1)        Delta(put) = -e^(-rf·T)·N(-d1)
Gamma       =  e^(-rf·T)·φ(d1) / (S·σ·√T)
Vega        =  S·e^(-rf·T)·φ(d1)·√T
```

Theta and rho are derived analytically; the exact formulas live in `docs/pricing-maths.md`.

**Conventions (fixed for v1):** spot delta without premium adjustment; premium quoted in the quote currency; vol is a flat or interpolated annualised number; ACT/365.

### 4.2 Interfaces

```csharp
public interface IPricingModel
{
    string Name { get; }
    bool Supports(IOption option);
    PricingResult Price(in PricingInput input);
}

public readonly record struct PricingInput(
    double Spot, double Strike, double TimeToExpiry,
    double DomesticRate, double ForeignRate, double Vol, OptionType Type);

public readonly record struct PricingResult(double Price, double Delta, double Gamma, double Vega, double Theta);
```

- `PricingInput` and `PricingResult` are `readonly record struct` so the hot path allocates nothing (NFR-2).
- The core maths uses `double`; conversion to `decimal` happens at the domain boundary, and the rationale is recorded in section 13.
- `IPricingModel` implementations are registered in `PricingModelRegistry` (generic keyed lookup; FR-7).

### 4.3 Engine

```csharp
public interface IPricingEngine
{
    Result<PricingResult> Price(IOption option, MarketSnapshot snapshot);
}
```

`PricingEngine` resolves the model, pulls vol from `IVolSurface`, rates from `IRateCurve`, computes year fraction using the injected `TimeProvider`, and returns results.

### 4.4 Vol surface and curves

```csharp
public interface IVolSurface { double GetVol(CurrencyPair pair, Tenor tenor, double strikeOrDelta); }
public interface IRateCurve  { double GetRate(Currency ccy, Tenor tenor); }
```

Backed by sorted grids with linear interpolation; loaded via the options pattern (`VolSurfaceOptions`).

### 4.5 Normal distribution

Own implementation of N(x) via a high-accuracy erf approximation (e.g. Hart or W. J. Cody), tested against known values. A good place to demonstrate `static` helpers and `MathF`/`Math`.

## 5. Market data (`FxLab.MarketData`)

### 5.1 Types

```csharp
public readonly record struct Tick(CurrencyPair Pair, decimal Bid, decimal Ask, DateTimeOffset Timestamp)
{
    public decimal Mid => (Bid + Ask) / 2m;
}

public sealed record MarketSnapshot(IReadOnlyDictionary<CurrencyPair, Tick> Spots, DateTimeOffset AsOf);
```

### 5.2 Simulator

`TickSimulator : BackgroundService` (or a plain `IAsyncDisposable` for tests) producing ticks with geometric Brownian motion:

```
S(t+dt) = S(t) · exp( (μ - σ²/2)·dt + σ·√dt·Z ),  Z ~ N(0,1)
```

- Seeded `Random` injected via `IRandomSource` for determinism (NFR-7).
- Tick interval driven by `PeriodicTimer` and the injected `TimeProvider`.
- Cancels cleanly via `CancellationToken` (FR-8 AC3).

### 5.3 Distribution

```mermaid
flowchart LR
    SIM[TickSimulator] -->|writes| IN[Channel<Tick> inbound]
    IN --> DIST[Distributor loop]
    DIST --> S1[Subscriber channel 1<br/>bounded]
    DIST --> S2[Subscriber channel 2<br/>bounded]
    DIST --> CACHE[(ConcurrentDictionary<br/>latest tick per pair)]
```

- One **bounded `Channel<Tick>` per subscriber** with `BoundedChannelFullMode.DropOldest` (conflation-style: latest data matters more than every tick).
- Each subscription is an `IAsyncEnumerable<Tick>` wrapped in an `IAsyncDisposable` handle that unregisters on dispose (FR-9).
- `ISnapshotCache` exposes `TryGet(pair, out Tick)` and `GetSnapshot()`.

```csharp
public interface IMarketDataFeed
{
    IMarketDataSubscription Subscribe(IReadOnlyCollection<CurrencyPair> pairs);
    MarketSnapshot GetSnapshot();
}

public interface IMarketDataSubscription : IAsyncDisposable
{
    IAsyncEnumerable<Tick> ReadAllAsync(CancellationToken ct);
}
```

## 6. Application layer (`FxLab.Application`)

### 6.1 RFQ service

```csharp
public interface IRfqService
{
    Task<Result<Rfq>> SubmitAsync(SubmitRfqCommand cmd, CancellationToken ct);
    IAsyncEnumerable<Quote> StreamQuotesAsync(Guid rfqId, CancellationToken ct);
    Task<Result<Trade>> AcceptAsync(Guid rfqId, Guid quoteId, string idempotencyKey, CancellationToken ct);
    Task<Result<Unit>> RejectAsync(Guid rfqId, CancellationToken ct);
    Task<Rfq?> GetAsync(Guid rfqId, CancellationToken ct);
}
```

### 6.2 Quote streaming sequence

```mermaid
sequenceDiagram
    participant C as Client
    participant A as API / Hub
    participant R as RfqService
    participant M as MarketDataFeed
    participant P as PricingEngine
    C->>A: POST /rfqs
    A->>R: SubmitAsync
    R-->>A: Rfq (Requested)
    C->>A: stream quotes (rfqId)
    A->>R: StreamQuotesAsync
    loop until accepted / rejected / expired / cancelled
        M-->>R: Tick (spot moved > threshold) or timer
        R->>P: Price(option, snapshot)
        P-->>R: PricingResult
        R->>R: apply spread, build Quote, Rfq.ApplyQuote
        R-->>A: Quote
        A-->>C: Quote
    end
    C->>A: POST /rfqs/{id}/accept
    A->>R: AcceptAsync
    R->>R: validate quote, Rfq.Accept, persist trade (transaction)
    R-->>A: Trade
```

### 6.3 Concurrency model

- Each active RFQ has a small **per-RFQ actor-style loop** (a `Channel<RfqCommand>` consumed by a single reader), so state changes for one RFQ are serialised without locks. Accept, reject, expiry and tick-driven requotes all enqueue commands.
- Active RFQs are tracked in a `ConcurrentDictionary<Guid, RfqSession>`.
- Expiry uses a per-session timer (`TimeProvider.CreateTimer`) that enqueues an `Expire` command.
- Idempotent accept: a `ConcurrentDictionary<string, Trade>` (and a unique DB index) keyed by idempotency key.

### 6.4 Spread

`ISpreadPolicy.Apply(PricingResult, IOption) -> decimal`, driven by `IOptionsMonitor<SpreadOptions>` so config changes take effect live (FR-14).

### 6.5 Risk

`RiskAggregator` computes `delta`/`vega` per pair via LINQ `GroupBy`/`Sum` over trades, plus an incrementally updated in-memory view maintained by a `TradeBooked` event/notification. A reconciliation test compares the incremental view to a full recompute (FR-16 AC2).

## 7. Persistence (`FxLab.Persistence`)

### 7.1 Entities and tables

| Table | Key columns |
|-------|-------------|
| `Rfqs` | `Id` (PK), `ClientRef`, `Pair`, `OptionType`, `Strike`, `Expiry`, `NotionalAmount`, `NotionalCcy`, `Direction`, `State`, `CreatedAt`, `UpdatedAt` |
| `Quotes` | `Id` (PK), `RfqId` (FK), `Sequence`, `Premium`, `Delta`, `Gamma`, `Vega`, `Theta`, `ValidUntil`, `CreatedAt`. Unique `(RfqId, Sequence)` |
| `Trades` | `Id` (PK), `RfqId` (FK, unique), `Premium`, Greeks at execution, `ExecutedAt`, `IdempotencyKey` (unique) |

### 7.2 Design notes

- `FxLabDbContext` with fluent configuration (`IEntityTypeConfiguration<T>`), value converters for `Currency`, `CurrencyPair`, `Money`.
- Repositories are thin (`IRfqRepository`, `ITradeRepository`) and are mainly there to demonstrate the abstraction and its trade-offs vs using `DbContext` directly. The decision is recorded in section 13.
- Unit of work: `SaveChangesAsync` wraps "update RFQ state + insert trade" in one transaction (FR-15 AC2).
- Concurrency tokens (`rowversion` or a version column) on `Rfqs`.
- Quotes are persisted in batches to avoid a write per tick (batched writer using a `Channel<Quote>`).
- SQLite for dev/test; migrations committed.

## 8. API (`FxLab.Api`)

### 8.1 HTTP endpoints (minimal APIs, grouped)

| Method | Route | Purpose | FR |
|--------|-------|---------|----|
| POST | `/rfqs` | Submit RFQ | FR-11 |
| GET | `/rfqs/{id}` | Get RFQ + latest quote | FR-11 |
| POST | `/rfqs/{id}/accept` | Accept (body: `quoteId`, header: `Idempotency-Key`) | FR-13 |
| POST | `/rfqs/{id}/reject` | Reject | FR-13 |
| GET | `/trades` | Query blotter (`from`, `to`, `pair`) | FR-15 |
| GET | `/risk` | Aggregate risk | FR-16 |
| GET | `/health` | Liveness and readiness | NFR-6 |

Errors use RFC 7807 `ProblemDetails`; `Result<T>` failures map to 400/404/409 in a single endpoint filter.

### 8.2 Streaming

SignalR hub `QuoteHub` with `IAsyncEnumerable<QuoteDto> StreamQuotes(Guid rfqId, CancellationToken ct)`. Disconnection cancels the token, which unwinds the RFQ stream (FR-12 AC3). (gRPC server streaming is the alternative to compare.)

### 8.3 Cross-cutting

- DI composition root in `Program.cs`, one `AddXxx()` extension per module.
- Options validated on start (`ValidateOnStart`).
- Middleware: correlation ID, request logging, exception to ProblemDetails.
- Logging via `ILogger<T>` with scopes carrying `RfqId` and `CorrelationId`; Serilog sink to console and file.

## 9. Console client

`FxLab.ConsoleClient` uses `HttpClient` + SignalR client. A simple command loop: `submit`, `watch`, `accept`, `reject`. Renders a live-updating quote line. It demonstrates `async` streams on the consumer side and graceful `Ctrl+C` cancellation.

## 10. Error handling and resilience

| Situation | Handling |
|-----------|----------|
| Invalid RFQ input | `Result` failure, 400 ProblemDetails with field errors |
| Illegal state transition | `Result` failure, 409 |
| Stale or expired quote | `Result` failure, 409 with clear code |
| Persistence transient failure | Polly retry with jittered backoff; circuit breaker on repeated failure |
| Subscriber too slow | Drop-oldest on its own channel; metric incremented |
| Programmer error (null, out-of-range) | Exception, caught only by the top-level handler |
| Shutdown | `CancellationToken` flows everywhere; `IAsyncDisposable` for subscriptions |

## 11. Testing strategy

| Layer | Approach |
|-------|----------|
| Domain | xUnit; table-driven tests with `[Theory]`; property-based tests (FsCheck) for `Money` algebra |
| Pricing | Reference values; put-call parity; finite-difference Greek checks; property tests (price monotonic in vol) |
| Market data | Deterministic via seeded RNG and `FakeTimeProvider`; concurrency stress tests with many subscribers |
| Application | Fake feed + fake clock; test each state machine transition including illegal ones; idempotency tests |
| Persistence | SQLite in-memory; transaction rollback test |
| API | `WebApplicationFactory` integration tests incl. streaming |
| Architecture | `NetArchTest` to enforce dependency direction |
| Performance | BenchmarkDotNet for pricer (time and allocations); load test for distributor |

Mocking: NSubstitute or Moq where fakes are impractical; hand-written fakes preferred for clocks, feeds and repositories.

## 12. Tooling and delivery

- GitHub Actions: restore, build (warnings as errors), `dotnet format --verify-no-changes`, test with coverage, upload report.
- Dockerfile for the API; `docker-compose.yml` to run API plus client.
- `Directory.Build.props` sets `TargetFramework` (`net10.0`), `Nullable`, `ImplicitUsings`, `TreatWarningsAsErrors` and `LangVersion` for every project; individual `.csproj` files do not repeat them.
- `Directory.Packages.props` for central package management.

## 13. Key design decisions

| # | Decision | Rationale | Alternatives |
|---|----------|-----------|--------------|
| D-1 | Modular monolith | Simple to run and debug; boundaries still enforced | Microservices (overkill for a learning project) |
| D-2 | `double` in pricing core, `decimal` in domain/money | Speed and `Math` support in the maths; exactness for amounts | `decimal` everywhere (slow, no `Math.Exp`) |
| D-3 | `Result<T>` for validation, exceptions for bugs | Explicit flow at boundaries; avoids exception cost on expected failures | Exceptions only |
| D-4 | Bounded channel per subscriber, drop-oldest | Slow consumers cannot stall the system; latest price is what matters | Unbounded (memory risk), block (head-of-line blocking) |
| D-5 | Per-RFQ command channel (actor style) | Serialises state changes without locks | `lock` per RFQ, `SemaphoreSlim` |
| D-6 | Injected `TimeProvider` and RNG | Deterministic, fast tests | Static `DateTime.UtcNow`, `Random.Shared` |
| D-7 | Thin repositories over EF Core | Demonstrates the pattern and its trade-offs; easy to fake in application tests | Use `DbContext` directly |
| D-8 | SignalR first, gRPC as follow-up comparison | Simplest browser-compatible streaming | gRPC first |
| D-9 | `Result<T>` is a struct with private constructors and an explicit `IsSuccess` flag | Illegal states cannot be built, and an uninitialised `default` is a failure, not a success | Positional `record struct (Value, Error)`, where `default` looks successful |
| D-10 | Text parsing offers `TryParse` plus `Parse` that throws `FormatException` | Follows the .NET convention; bad text is expected input, so it needs a non-throwing path | `Parse` only (exceptions for expected input), or `Result<T>` for parsing |
| D-11 | `Money` currency mismatch throws `InvalidOperationException` | Mixing currencies is a programmer error (D-3), and `Result` would clutter arithmetic operators | `Result<Money>` from every operator |
| D-12 | Shared build config: `Directory.Build.props`, `Directory.Packages.props`, warnings as errors, .NET 10 (LTS) | One place to change settings; strictness from day one; .NET 8 is out of support | Per-project settings; .NET 8 |
| D-13 | `Tenor` is a day-count bucket (D=1, W=7, M=30, Y=365) | Only needed to index vol and rate lookups; calendar arithmetic is out of scope | Calendar-based periods with business-day rules |

## 14. Requirement traceability

| Requirement | Design section |
|-------------|----------------|
| FR-1, FR-2, FR-3 | 3.1, 3.2 |
| FR-4, FR-5, FR-7 | 4.1, 4.2, 4.3 |
| FR-6, FR-10 | 4.4 |
| FR-8, FR-9 | 5 |
| FR-11, FR-12, FR-13 | 3.4, 3.5, 6.1, 6.2, 6.3 |
| FR-14 | 6.4 |
| FR-15, FR-17 | 7 |
| FR-16 | 6.5 |
| FR-18, FR-19 | 8 |
| FR-20 | 9 |
| NFR-2 | 4.2, 11 |
| NFR-3, NFR-4 | 5.3, 6.3 |
| NFR-5 | 10 |
| NFR-6 | 8.3 |
| NFR-7 | 5.2, D-6 |
| NFR-8, NFR-9, NFR-10 | 12 |