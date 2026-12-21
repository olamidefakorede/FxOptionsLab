# Pricing benchmark results

Run the benchmarks with:

```sh
dotnet run --configuration Release --project benchmarks/FxLab.Benchmarks/FxLab.Benchmarks.csproj
```

The harness uses BenchmarkDotNet `ShortRun` (one launch, three warmups and three measured iterations) with `MemoryDiagnoser`. The engine benchmark uses fixed in-memory curve/surface providers to measure engine overhead without grid lookup costs. Results are indicative; use a longer job for formal comparisons.

## Environment

- Apple M3 Pro, macOS 26.7.3
- .NET SDK 10.0.404; .NET runtime 10.0.15, Arm64 RyuJIT
- BenchmarkDotNet 0.15.2

## Baseline versus optimized run

The baseline used a heap-allocated array for each tree valuation and recalculated the same node multiplier in the terminal-node loop. The optimized version uses `stackalloc`/`Span<double>` for the bounded tree buffer and computes that multiplier once outside the loop.

| Operation | Baseline mean | Baseline allocation | Optimized mean | Optimized allocation |
|---|---:|---:|---:|---:|
| Garman-Kohlhagen price and Greeks | 39.69 ns | 0 B | 34.93 ns | 0 B |
| Garman-Kohlhagen model price and Greeks | 40.64 ns | 0 B | 35.41 ns | 0 B |
| Pricing engine price and Greeks | 98.16 ns | 0 B | 94.56 ns | 0 B |
| CRR / 256 steps | 75.28 us | 8,320 B | 53.20 us | 0 B |
| CRR / 2,048 steps | 4.521 ms | 65,664 B | 3.156 ms | 0 B |

The CRR change removes per-valuation heap allocation and improves measured runtime by about 29% at 256 steps and 30% at 2,048 steps. The Garman-Kohlhagen and engine code did not change between runs; their small timing differences are measurement variation.

The closed-form model and engine path meet NFR-2 in this benchmark. The CRR model is intentionally slower because its tree has quadratic work in the number of steps: even after optimization, 256 steps takes about 53 us. If NFR-2 is intended to apply to every registered model, the CRR implementation does not meet that target; the benchmark makes that gap explicit.
