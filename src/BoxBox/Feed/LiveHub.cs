using Microsoft.AspNetCore.SignalR;

namespace BoxBox.Feed;

internal sealed class LiveHub(LiveFeed feed) : Hub
{
    public const string Path = "/api/live";

    public const int SendBufferBytes = 16 * 1024;

    public IAsyncEnumerable<LiveMessage> StreamLive(CancellationToken cancellationToken) => feed.ReadMessagesAsync(cancellationToken);
}
