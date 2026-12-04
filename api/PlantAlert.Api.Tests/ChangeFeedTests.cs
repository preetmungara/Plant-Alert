using PlantAlert.Api.Services;

namespace PlantAlert.Api.Tests;

public class ChangeFeedTests
{
    [Test]
    public async Task Subscriber_GetsChangedOnConnectAndAgainOnPublish()
    {
        var feed = new ChangeFeed();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await using var events = feed.Subscribe(timeout.Token).GetAsyncEnumerator(timeout.Token);

        var onConnect = await events.MoveNextAsync();
        feed.Publish();
        var onPublish = await events.MoveNextAsync();

        Assert.Multiple(() =>
        {
            Assert.That(onConnect, Is.True);
            Assert.That(onPublish, Is.True);
            Assert.That(events.Current.EventType, Is.EqualTo("changed"));
        });
    }

    [Test]
    public async Task IdleSubscriber_GetsKeepAlive_NotChanged()
    {
        var feed = new ChangeFeed { KeepAliveInterval = TimeSpan.FromMilliseconds(50) };
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await using var events = feed.Subscribe(timeout.Token).GetAsyncEnumerator(timeout.Token);

        await events.MoveNextAsync();
        await events.MoveNextAsync();

        Assert.That(events.Current.EventType, Is.EqualTo("keepalive"));
    }
}
