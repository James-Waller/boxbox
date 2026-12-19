using Microsoft.AspNetCore.SignalR;

namespace BoxBox.Feed;

internal sealed class LiveHub(LiveFeed feed) : Hub
{
    public const string Path = "/api/live";

    [HubMethodName("ReadNext")]
    public Task<LiveMessage> ReadNextAsync()
    {
        if (!Context.Items.TryGetValue(typeof(LiveReader), out object? item) || item is not LiveReader liveReader)
        {
            liveReader = feed.CreateReader();
            Context.Items[typeof(LiveReader)] = liveReader;
        }

        return liveReader.ReadNextAsync(Context.ConnectionAborted);
    }
}
