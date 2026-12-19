namespace BoxBox.Feed;

internal sealed class LiveReader(LiveFeed feed)
{
    private LiveState? _sent;

    public async Task<LiveMessage> ReadNextAsync(CancellationToken cancellationToken)
    {
        for (LiveState state = feed.Latest; ; state = await feed.WaitForNextStateAsync(cancellationToken))
        {
            if (LiveMessage.TryCreate(_sent, state) is { } message)
            {
                _sent = state;
                return message;
            }
        }
    }
}
