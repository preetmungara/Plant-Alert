using System.Collections.Concurrent;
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

    public async IAsyncEnumerable<string> Subscribe([EnumeratorCancellation] CancellationToken cancellationToken)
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
                heartbeat.CancelAfter(TimeSpan.FromSeconds(30));
                string item;
                try
                {
                    item = await channel.Reader.ReadAsync(heartbeat.Token);
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    item = "changed";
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
