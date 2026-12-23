# Market data feed variants

The market-data project includes both a channel distributor and a small event-based feed.

| Concern | `MarketDataDistributor` | `EventMarketDataFeed` |
|---|---|---|
| Delivery | Asynchronous `IAsyncEnumerable<Tick>` subscription | Synchronous `Action<Tick>` event |
| Slow consumers | Each subscriber has a bounded buffer; when full, the oldest tick is dropped | Handlers execute inline; a slow handler blocks the publisher |
| Backpressure | The bounded inbound channel waits when full; subscriber queues do not block the fan-out loop | No buffering or backpressure |
| Unsubscribe / shutdown | Subscription is `IAsyncDisposable`; distributor completes its pump and subscriptions | Event handlers are removed by normal event unsubscription |
| Best fit | Concurrent feeds where consumers must be isolated | Simple in-process notifications where handlers are fast |

The channel distributor is the production-oriented choice for this project: price updates are replaceable, so drop-oldest keeps each consumer current without letting a slow consumer stall everyone else. The event variant is included to demonstrate the simpler delegate/event approach and its synchronous trade-off.
