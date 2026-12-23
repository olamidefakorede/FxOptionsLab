using FxLab.MarketData;

namespace FxLab.MarketData.Tests;

public class EventMarketDataFeedTests
{
    [Fact]
    public void Publish_InvokesEverySubscribedHandlerSynchronously()
    {
        var feed = new EventMarketDataFeed();
        var received = new List<Tick>();
        feed.TickPublished += received.Add;
        feed.TickPublished += tick => received.Add(tick);
        var expected = MarketDataTestData.TickAt();

        feed.Publish(expected);

        Assert.Equal(new[] { expected, expected }, received);
    }
}