# Market data load-test result

Run the throughput and bounded-memory check in Release mode with:

```sh
dotnet test tests/FxLab.MarketData.Tests/FxLab.MarketData.Tests.csproj \
  --configuration Release \
  --filter FullyQualifiedName~MarketDataLoadTests \
  --logger "console;verbosity=detailed"
```

`MarketDataLoadTests` warms the distributor, then publishes 100,000 ticks through one bounded inbound channel to 10 subscribers with no readers. It waits for the distributor to process the full batch, checks the measured rate against 10,000 ticks/second, verifies that each fixed-size subscriber buffer drops old ticks, and checks retained managed memory after collection. The latest-tick cache remains one entry for the one pair; it does not retain the full tick history.

One Release run on an Apple M3 Pro with .NET 10.0.15 processed **407,991 ticks/second**, dropped **1,019,360** old subscriber-buffer ticks, and retained **no additional managed memory** after collection (the measured delta was -52,328 bytes). Throughput and retained-memory numbers vary with machine load; the test's pass/fail criteria are the requirement.
