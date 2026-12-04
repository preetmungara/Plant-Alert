using System.Collections.Concurrent;
using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace PlantAlert.Api.Services;

public class ChangeFeed
{
    private readonly ConcurrentDictionary<Guid, Channel<string>> subscribers = new();

    public void Publish()
    {
        foreach (var channel in subscribers.Values) channel.Writer.TryWrite("changed");
    }

    public TimeSpan KeepAliveInterval { get; init; } = TimeSpan.FromSeconds(30);

    public async IAsyncEnumerable<SseItem<string>> Subscribe([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();
        var channel = Channel.CreateBounded<string>(new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropOldest });
        channel.Writer.TryWrite("changed");
        subscribers[id] = channel;
        try
        {
            while (true)
            {
                using var heartbeat = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                heartbeat.CancelAfter(KeepAliveInterval);
                SseItem<string> item;
                try
                {
                    item = new SseItem<string>(await channel.Reader.ReadAsync(heartbeat.Token), "changed");
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    item = new SseItem<string>("keepalive", "keepalive");
                }
                yield return item;
            }
        }
        finally
        {
            subscribers.TryRemove(id, out _);
        }
    }
}
