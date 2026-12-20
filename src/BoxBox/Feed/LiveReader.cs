namespace BoxBox.Feed;

internal sealed class LiveReader(LiveFeed feed)
{
    private LiveState? _sent;

    public async Task<LiveMessage> ReadNextAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            Task<LiveState> next = feed.NextState;
            LiveState state = feed.Latest;

            if (LiveMessage.TryCreate(_sent, state) is { } message)
            {
                _sent = state;
                return message;
            }

            await next.WaitAsync(cancellationToken);
        }
    }
}
