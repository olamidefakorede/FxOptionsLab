# FxOptionsLab: Requirements

A learning project: a mini FX options e-trading platform built in C# / .NET. It covers the core areas of the language through a realistic trading domain.

> **Scope note:** This project uses only public models (Garman-Kohlhagen), simulated data and invented conventions. It must not contain any employer code, data, schemas, or proprietary logic.

---

## 1. Purpose and goals

| ID | Goal |
|----|------|
| G-1 | Learn and demonstrate the core areas of C# (types, generics, LINQ, async, concurrency, DI, EF Core, testing) in one coherent codebase. |
| G-2 | Mirror the shape of an FX options e-trading system: market data in, pricing, RFQ workflow, trade capture, risk view. |
| G-3 | Produce a portfolio-quality repo with tests, benchmarks, CI and documentation. |

### Non-goals
- No real market connectivity, no real money, no real client data.
- No exotic or path-dependent options beyond a stretch goal (barriers).
- No production-grade security, entitlements or regulatory reporting.
- No front-end beyond a console client (a web UI is a stretch goal).

## 2. Glossary

- **Spot (S):** current FX rate, e.g. EURUSD = 1.0850.
- **Domestic / foreign rate (rd, rf):** interest rates of the quote and base currency.
- **Vol (σ):** annualised implied volatility.
- **RFQ:** request for quote. A client asks for a price on a specific option.
- **Greeks:** sensitivities of option value (delta, gamma, vega, theta).
- **Blotter:** list of executed trades.

## 3. Functional requirements

Each requirement has acceptance criteria (AC) written so they can become tests.

### 3.1 Domain model

**FR-1 Currencies and pairs**
The system shall model currencies and currency pairs as strongly typed values.
- AC1: `CurrencyPair.Parse("EURUSD")` returns base `EUR`, quote `USD`; invalid input throws a typed exception or returns a failure result.
- AC2: Two pairs with the same currencies are equal and hash identically.
- AC3: Unsupported currency codes are rejected at construction.

**FR-2 Money and notional**
The system shall represent amounts as `Money` (decimal amount + currency).
- AC1: Adding or subtracting `Money` of different currencies is rejected.
- AC2: Arithmetic operators are overloaded for same-currency `Money`.
- AC3: `Money` is an immutable value type.

**FR-3 Option instruments**
The system shall model vanilla European options (call/put) with strike, expiry, notional, and buy/sell direction.
- AC1: Instruments are immutable and validated (strike > 0, expiry in the future at creation, notional > 0).
- AC2: Instruments are exposed behind an `IOption` abstraction so new option types can be added without changing consumers.
- AC3: *(Stretch)* A `BarrierOption` type can be added without modifying the pricing engine's public API.

### 3.2 Pricing

**FR-4 Vanilla pricing**
The system shall price European FX options using the Garman-Kohlhagen model.
- AC1: Prices match reference values to 1e-6 for a published set of test cases.
- AC2: Put-call parity holds: `C - P = S·e^(-rf·T) - K·e^(-rd·T)` within 1e-9.
- AC3: As expiry approaches zero, price converges to intrinsic value.
- AC4: Invalid inputs (σ ≤ 0, T < 0, S ≤ 0, K ≤ 0) yield a defined error, never `NaN`.

**FR-5 Greeks**
The system shall calculate delta, gamma, vega and theta.
- AC1: Analytic Greeks agree with finite-difference bumps within a stated tolerance.
- AC2: Delta of a call is in [0, 1] and of a put in [-1, 0].
- AC3: Greeks scale linearly with notional and sign with buy/sell direction.

**FR-6 Volatility surface**
The system shall look up implied vol by tenor and strike/delta bucket with interpolation.
- AC1: Exact grid points return their stored vol.
- AC2: Points between grid nodes are linearly interpolated; points outside the grid are clamped or rejected per configuration.

**FR-7 Pricing extensibility**
The pricing engine shall accept pluggable pricing models via a common interface.
- AC1: A second model (e.g. a simple binomial tree) can be registered and selected per instrument without code changes in callers.

### 3.3 Market data

**FR-8 Simulated spot feed**
The system shall generate spot ticks for a configurable set of pairs using a stochastic process (geometric Brownian motion).
- AC1: Tick rate, volatility and seed are configurable; a fixed seed reproduces the same series.
- AC2: Ticks are immutable messages with pair, bid, ask, mid and timestamp.
- AC3: The feed can be started, stopped and cancelled cleanly without leaking tasks.

**FR-9 Market data distribution**
The system shall distribute ticks to multiple concurrent subscribers.
- AC1: A slow subscriber does not block other subscribers (bounded buffer with a documented drop or backpressure policy).
- AC2: Subscribers can consume ticks as an `IAsyncEnumerable<Tick>`.
- AC3: The latest snapshot per pair is available through a thread-safe cache.

**FR-10 Curves and vol data**
The system shall provide simulated interest rate curves and a volatility surface from configuration.

### 3.4 RFQ workflow

**FR-11 Submit RFQ**
A client shall be able to submit an RFQ specifying pair, option type, strike, expiry, notional, and direction.
- AC1: Invalid RFQs are rejected with a structured error response (field-level messages).
- AC2: Each accepted RFQ gets a unique ID and enters the `Requested` state.

**FR-12 Streaming quotes**
The system shall stream refreshed quotes for an active RFQ until it is accepted, rejected, or expires.
- AC1: Each quote has price, Greeks, validity time and a sequence number.
- AC2: Quotes update when spot changes by more than a configurable threshold or on a timer.
- AC3: Streaming stops promptly when the client disconnects or the RFQ leaves the `Quoted` state.

**FR-13 RFQ lifecycle**
The RFQ shall follow an explicit state machine:
`Requested → Quoted → Accepted | Rejected | Expired | Cancelled`.
- AC1: Illegal transitions are rejected and logged (e.g. `Expired → Accepted`).
- AC2: A quote past its validity time cannot be accepted.
- AC3: Acceptance is idempotent for the same client request key.

**FR-14 Spread and margin**
The system shall apply a configurable spread (in vol points or basis points) on top of mid price per pair and notional tier.
- AC1: The spread configuration can be changed at runtime without restarting (options monitoring).

### 3.5 Trade capture and risk

**FR-15 Trade blotter**
Accepted RFQs shall be stored as trades with price, Greeks at execution, timestamp and client reference.
- AC1: Trades are persisted and retrievable by ID, date range and pair.
- AC2: Persisting is transactional with the RFQ state change.

**FR-16 Risk view**
The system shall expose aggregate delta and vega by currency pair and overall.
- AC1: Aggregates update when a new trade is booked.
- AC2: Aggregates reconcile with a full recomputation from stored trades (test).

**FR-17 Quote and event history**
The system shall store RFQ and quote history for later analysis.
- AC1: History can be queried by RFQ ID with ordering by sequence number.

### 3.6 Interfaces

**FR-18 HTTP API**
The system shall expose:
- `POST /rfqs`: submit an RFQ
- `GET /rfqs/{id}`: current state
- `POST /rfqs/{id}/accept` and `/reject`
- `GET /trades`: query blotter
- `GET /risk`: aggregate risk
- `GET /health`

**FR-19 Streaming interface**
The system shall provide a streaming endpoint for quotes (SignalR or gRPC server streaming).

**FR-20 Console client**
A console client shall allow submitting an RFQ, watching the quote stream, and accepting or rejecting.

## 4. Non-functional requirements

| ID | Requirement |
|----|-------------|
| NFR-1 | **Correctness:** all pricing and Greek maths covered by unit and property-based tests. |
| NFR-2 | **Performance:** pricing a single vanilla option incl. Greeks under 1 µs mean on a typical dev machine, with zero heap allocations in the hot path (measured with BenchmarkDotNet). |
| NFR-3 | **Throughput:** the feed and distributor handle at least 10,000 ticks/second across 10 subscribers without unbounded memory growth. |
| NFR-4 | **Thread safety:** no data races; shared state is immutable or properly synchronised; verified through stress tests. |
| NFR-5 | **Resilience:** transient persistence failures are retried (Polly); timeouts on all outbound operations. |
| NFR-6 | **Observability:** structured logging with correlation IDs per RFQ; basic metrics (quotes/sec, active RFQs). |
| NFR-7 | **Testability:** time and randomness are injected (`TimeProvider`, seeded RNG) so tests are deterministic. |
| NFR-8 | **Code quality:** nullable reference types enabled, warnings as errors, analyzers on, `.editorconfig` enforced in CI. |
| NFR-9 | **Portability:** runs on Windows, macOS and Linux with .NET 8 (LTS) or later; containerised with Docker. |
| NFR-10 | **Test coverage:** at least 85% line coverage on Domain and Pricing; at least 70% overall. |

## 5. C# language and platform coverage

The project is complete when every row can be pointed at in the code.

| Area | Where it is exercised |
|------|-----------------------|
| Types: classes, structs, records, enums, interfaces, abstract classes | Domain model |
| Immutability, `init`, `readonly struct`, `with` expressions | `Money`, `Tick`, `Quote` |
| Generics and constraints | `Result<T>`, `IRepository<T>`, pricing model registry |
| Nullable reference types | All projects |
| Pattern matching, switch expressions | State machine, instrument dispatch |
| Delegates, `Func`/`Action`, events | Pricing hooks, feed events |
| Extension methods | Domain helpers, LINQ-style utilities |
| Operator overloading, `IEquatable`, `IComparable` | `Money`, `CurrencyPair`, `Tenor` |
| LINQ | Blotter queries, risk aggregation |
| Exceptions and result types | Validation, error handling policy |
| `IDisposable` / `IAsyncDisposable` | Feed, subscriptions |
| `Span<T>`, `stackalloc`, allocation-free code | Pricing hot path, benchmarks |
| `async` / `await`, `Task`, `ValueTask`, `CancellationToken` | Feed, API, client |
| `Channel<T>`, `IAsyncEnumerable<T>` | Market data distribution, quote streaming |
| Locks, `Interlocked`, `ConcurrentDictionary` | Snapshot cache, counters |
| Dependency injection, options pattern, configuration | API host |
| ASP.NET Core minimal APIs or controllers, middleware | RFQ service |
| SignalR or gRPC | Quote streaming |
| EF Core, migrations, async queries | Persistence |
| Reflection and attributes (light) | Model registration, custom validation attribute |
| Testing: xUnit, mocking, property-based, integration | All layers |

## 6. Constraints and assumptions

- Target framework: .NET 8 (LTS) minimum; C# 12 or later.
- Single-process deployment is acceptable for v1; services are separable by interface.
- SQLite for development and tests; the SQL Server provider is a stretch goal.
- All times in UTC. Business-day and holiday calendars are out of scope (year fractions use ACT/365).
- Pricing conventions (e.g. premium currency, delta convention) are fixed and documented in `design.md`.

## 7. Acceptance of the project (definition of done)

1. All FR acceptance criteria have automated tests that pass.
2. NFR-2 and NFR-3 are demonstrated with committed benchmark and load-test results.
3. CI builds, tests and checks formatting on every push.
4. README explains architecture, how to run, and a short demo walkthrough.
5. The C# coverage table in section 5 has a code pointer for every row.

## 8. Stretch goals

- Barrier options with a Monte Carlo pricer (`Parallel.For`, `Span<T>`).
- Smile-aware pricing with delta-based vol surface.
- Web dashboard with live blotter and risk.
- OpenTelemetry tracing and a Grafana dashboard.
- Tick history export to Parquet for analytics.
