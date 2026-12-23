# FxOptionsLab: Tasks

Implementation plan for `requirement.md` and `design.md`. Work top to bottom; each phase ends with something runnable and tested.

**Legend:** `[ ]` to do, `[~]` in progress, `[x]` done. Tags in brackets show the requirement(s) satisfied. **C#:** lists the language areas the task practises.

**Rule for every task:** write the test alongside the code, keep the build green, commit small.

---

## Phase 0: Setup

- [x] **0.1** Create the solution and projects per `design.md` section 2 (`src/`, `tests/`, `benchmarks/`).
- [x] **0.2** Add `Directory.Build.props` (nullable on, warnings as errors, latest LangVersion, analyzers) and `Directory.Packages.props`. [NFR-8]
- [x] **0.3** Add `.editorconfig`, `.gitignore`, `README.md` skeleton, `LICENSE`.
- [x] **0.4** Add xUnit, FluentAssertions (or Shouldly), FsCheck to the test projects.
- [x] **0.5** GitHub Actions workflow: restore, build, format check, test, coverage. [NFR-8, NFR-10]
- [x] **0.6** Create `docs/` with a short ADR template; record D-1 to D-8 from `design.md`.

**Done when:** `dotnet build` and `dotnet test` pass on an empty-but-wired solution, and CI is green.

---

## Phase 1: Domain model

C#: records, structs, enums, interfaces, nullable reference types, operator overloading, equality, pattern matching, generics, exceptions vs results.

- [x] **1.1** `Currency` (allow-listed, validated) and `CurrencyPair.Parse` with tests. [FR-1]
- [x] **1.2** `Money` as `readonly record struct` with `+`, `-`, `*` operators and currency-mismatch guard. [FR-2]
- [x] **1.3** `Tenor` with `IComparable<Tenor>` and comparison operators. [FR-6]
- [x] **1.4** `Error`, `Unit` and `Result<T>` with `Match`, `Map`, `Bind` (extension methods). [D-3]
- [x] **1.5** `OptionType`, `Direction`, `IOption`, `VanillaOption.Create(...)` returning `Result`. [FR-3]
- [x] **1.6** `Greeks`, `Quote`, `Trade` records. [FR-12, FR-15]
- [x] **1.7** `Rfq` entity with state machine via `switch` expression over `(State, Command)`; exhaustive transition tests incl. illegal ones. [FR-13]
- [x] **1.8** Property-based tests for `Money` (associativity, identity, currency safety). [NFR-1]
- [x] **1.9** Custom validation attribute and a small reflection-based helper (e.g. discover all `IOption` implementations). *(light reflection and attributes coverage)*

**Done when:** all FR-1 to FR-3 and FR-13 (domain-level) acceptance criteria are covered by passing tests.

---

## Phase 2: Pricing library

C#: delegates, `Func`/`Action`, extension methods, LINQ, `readonly record struct`, `in` parameters, `Span<T>`, `static` helpers, benchmarks.

- [x] **2.1** Normal CDF and PDF helpers; test against known values (tolerance 1e-9). [FR-4]
- [x] **2.2** `PricingInput` / `PricingResult` as `readonly record struct`. [NFR-2]
- [x] **2.3** `GarmanKohlhagenModel` price for call and put; test against reference table. [FR-4]
- [x] **2.4** Put-call parity test and expiry-to-zero intrinsic test. [FR-4 AC2, AC3]
- [x] **2.5** Analytic delta, gamma, vega, theta; finite-difference verification tests. [FR-5]
- [x] **2.6** Input validation (σ ≤ 0, T < 0 and so on) returning `Result`, never `NaN`. [FR-4 AC4]
- [x] **2.7** `IVolSurface` and `IRateCurve` with grid + linear interpolation; options-bound config types. [FR-6, FR-10]
- [x] **2.8** `IPricingModel`, `PricingModelRegistry` (generic, keyed) and `PricingEngine` using `TimeProvider`. [FR-7]
- [x] **2.9** Second model: binomial tree (CRR); test that it converges to GK as steps grow. [FR-7 AC1]
- [x] **2.10** BenchmarkDotNet project: price+Greeks, with and without allocation; record baseline. [NFR-2]
- [x] **2.11** Optimise the hot path (remove allocations, consider `stackalloc`/`Span<T>` in the tree model, `AggressiveInlining`); record before and after. [NFR-2]
- [x] **2.12** Property tests: price increases with vol, call price decreases as strike increases. [NFR-1]

**Done when:** FR-4 to FR-7 pass, and benchmark results meet NFR-2 or the gap is documented.

---

## Phase 3: Market data and concurrency

C#: `async`/`await`, `Task`, `CancellationToken`, `PeriodicTimer`, `Channel<T>`, `IAsyncEnumerable<T>`, `IAsyncDisposable`, events, `ConcurrentDictionary`, `Interlocked`, locking.

- [x] **3.1** `Tick`, `MarketSnapshot`, `IRandomSource`, fake clock helpers (`FakeTimeProvider`). [FR-8, NFR-7]
- [x] **3.2** `TickSimulator` with GBM, seeded RNG, `PeriodicTimer`, cancellation; determinism test. [FR-8]
- [x] **3.3** `SnapshotCache` using `ConcurrentDictionary`; stress test with parallel writers and readers. [FR-9 AC3, NFR-4]
- [x] **3.4** `MarketDataDistributor`: inbound channel, per-subscriber bounded channel with drop-oldest. [FR-9]
- [x] **3.5** `IMarketDataSubscription` as `IAsyncEnumerable<Tick>` + `IAsyncDisposable` unsubscribe. [FR-9 AC2]
- [x] **3.6** Slow-subscriber test: one stalled consumer does not delay the others. [FR-9 AC1]
- [x] **3.7** Metrics counters with `Interlocked` (ticks in, ticks dropped); expose via a small `IMetrics`. [NFR-6]
- [x] **3.8** Add a C# `event`-based variant of the feed alongside the channel version and compare in a short doc. *(events/delegates coverage)*
- [x] **3.9** Load test: 10,000 ticks/sec, 10 subscribers, steady memory. [NFR-3]
- [x] **3.10** Clean shutdown test: no lingering tasks after `DisposeAsync`. [FR-8 AC3]

**Done when:** FR-8 and FR-9 pass and NFR-3 is demonstrated.

---

## Phase 4: RFQ service and API

C#: dependency injection, options pattern, `BackgroundService`, minimal APIs, middleware, filters, SignalR, `IAsyncEnumerable<T>` end to end, structured logging.

- [ ] **4.1** `ISpreadPolicy` + `SpreadOptions` via `IOptionsMonitor`; tests for tiered spreads and live reload. [FR-14]
- [ ] **4.2** `RfqSession`: per-RFQ command channel, single reader loop; commands for Quote, Accept, Reject, Expire, Cancel. [FR-13, D-5]
- [ ] **4.3** `RfqService.SubmitAsync` with validation to `Result`. [FR-11]
- [ ] **4.4** Quote generation loop: react to ticks over a threshold or timer, price, apply spread, produce `Quote`. [FR-12]
- [ ] **4.5** Expiry via `TimeProvider.CreateTimer`; test with fake clock. [FR-13 AC2]
- [ ] **4.6** `AcceptAsync` with idempotency key; tests for double-accept and stale quote. [FR-13 AC3]
- [ ] **4.7** In-memory repositories first so the API can run end to end before EF Core. [D-7]
- [ ] **4.8** ASP.NET Core host: composition root with one `AddXxx()` extension per module; `ValidateOnStart`. [NFR-8]
- [ ] **4.9** Minimal API endpoints + `Result` to `ProblemDetails` endpoint filter. [FR-18]
- [ ] **4.10** Middleware: correlation ID, request logging, global exception handler. [NFR-6]
- [ ] **4.11** `QuoteHub` SignalR streaming with cancellation on disconnect; integration test with `WebApplicationFactory`. [FR-19, FR-12 AC3]
- [ ] **4.12** Serilog structured logging with `RfqId` and `CorrelationId` scopes. [NFR-6]
- [ ] **4.13** `FxLab.ConsoleClient`: submit, watch stream, accept/reject, Ctrl+C handling. [FR-20]
- [ ] **4.14** Full-flow integration test: submit, stream 3 quotes, accept, verify trade. [FR-11 to FR-13]

**Done when:** you can run the API and console client side by side and trade a simulated option end to end.

---

## Phase 5: Persistence and risk

C#: EF Core, fluent configuration, value converters, migrations, async queries, transactions, LINQ `GroupBy`, expression trees (as used by EF).

- [ ] **5.1** `FxLabDbContext` + `IEntityTypeConfiguration` classes + value converters. [FR-15]
- [ ] **5.2** Initial migration; SQLite provider; apply on startup in dev. [FR-15]
- [ ] **5.3** EF-backed `IRfqRepository` and `ITradeRepository`; swap in via DI. [D-7]
- [ ] **5.4** Transactional accept: update RFQ state and insert trade in one `SaveChangesAsync`; rollback test. [FR-15 AC2]
- [ ] **5.5** Concurrency token on `Rfqs`; test conflicting updates. [NFR-4]
- [ ] **5.6** Unique constraints: `(RfqId, Sequence)` on quotes, idempotency key on trades. [FR-13 AC3]
- [ ] **5.7** Batched quote writer using `Channel<Quote>` and periodic flush. [FR-17]
- [ ] **5.8** `GET /trades` with date and pair filtering using LINQ; test query translation on SQLite. [FR-15 AC1]
- [ ] **5.9** `RiskAggregator` (LINQ `GroupBy`/`Sum`) + incremental updates on `TradeBooked`. [FR-16]
- [ ] **5.10** Reconciliation test: incremental view equals full recompute after random trade sequences. [FR-16 AC2]
- [ ] **5.11** `GET /risk` endpoint and client command. [FR-18]
- [ ] **5.12** Quote history query by RFQ ID ordered by sequence. [FR-17]

**Done when:** state survives restart and the risk view reconciles with the trades table.

---

## Phase 6: Quality, resilience, delivery

C#: Polly, reflection-based architecture tests, Docker, performance profiling.

- [ ] **6.1** Polly retry with jitter and circuit breaker around persistence calls; fault-injection tests. [NFR-5]
- [ ] **6.2** Timeouts on all outbound operations. [NFR-5]
- [ ] **6.3** `NetArchTest` rules enforcing the dependency direction. [design section 1]
- [ ] **6.4** Basic metrics endpoint (quotes/sec, active RFQs, dropped ticks). [NFR-6]
- [ ] **6.5** Raise coverage to NFR-10 targets; add missing tests. [NFR-10]
- [ ] **6.6** Dockerfile and `docker-compose.yml` (API plus client). [NFR-9]
- [ ] **6.7** README: architecture diagram, how to run, demo walkthrough (with terminal capture). [DoD 4]
- [ ] **6.8** Complete the C# coverage table in `requirement.md` section 5, linking each row to code. [DoD 5]
- [ ] **6.9** Final review pass: naming, XML docs on public APIs, remove dead code, check no sensitive or employer-specific material is present.

**Done when:** every item in the project definition of done (`requirement.md` section 7) is ticked.

---

## Phase 7: Stretch goals

- [ ] **7.1** `BarrierOption` + Monte Carlo pricer with `Parallel.For`, `ThreadLocal<Random>` and `Span<T>`. [FR-3 AC3]
- [ ] **7.2** Delta-based vol surface with smile interpolation.
- [ ] **7.3** gRPC server-streaming endpoint; write a short SignalR vs gRPC comparison.
- [ ] **7.4** Web dashboard (Blazor) with live blotter and risk.
- [ ] **7.5** OpenTelemetry traces and metrics to a local collector.
- [ ] **7.6** Export tick history to Parquet and analyse with a notebook (ties in with data engineering skills).
- [ ] **7.7** SQL Server provider with migrations and a Testcontainers-based test.

---

## Suggested session plan

| Session | Focus | Output |
|---------|-------|--------|
| 1 | Phase 0 + Phase 1 (1.1 to 1.5) | Solution skeleton, core value types, `Result<T>` |
| 2 | Phase 1 (1.6 to 1.9) | Full domain incl. RFQ state machine |
| 3 | Phase 2 (2.1 to 2.6) | Working GK pricer with Greeks and tests |
| 4 | Phase 2 (2.7 to 2.12) | Engine, curves, benchmarks |
| 5 | Phase 3 | Simulator and distributor |
| 6 | Phase 4 (4.1 to 4.7) | RFQ service end to end in memory |
| 7 | Phase 4 (4.8 to 4.14) | API, streaming, console client |
| 8 | Phase 5 | EF Core persistence and risk |
| 9 | Phase 6 | Hardening, Docker, docs |

## Progress log

| Date | Task(s) | Notes |
|------|---------|-------|
| 2026-12-21 | 2.8 to 2.12 | Added the TimeProvider-backed pricing engine and CRR model; verified pricing properties; added BenchmarkDotNet measurements and recorded the stack-allocation optimization in `pricing-benchmarks.md`. |
| 2026-12-21 | 3.1 to 3.10 | Added seeded GBM simulation, thread-safe snapshots, channel/event feeds, bounded subscriptions, metrics, shutdown tests, and documented load-test results. |
