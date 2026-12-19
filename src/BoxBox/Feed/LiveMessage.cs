namespace BoxBox.Feed;

internal sealed record LiveMessage(RunningOrderSnapshot Snapshot, DriverList? Drivers, GameStatus? Status)
{
    public static LiveMessage? TryCreate(LiveState? sent, LiveState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        DriverList? drivers = ReferenceEquals(state.Drivers, sent?.Drivers) ? null : state.Drivers;
        GameStatus? status = state.Status == sent?.Status ? null : state.Status;

        if (ReferenceEquals(state.Snapshot, sent?.Snapshot) && drivers is null && status is null)
        {
            return null;
        }

        return new LiveMessage(state.Snapshot, drivers, status);
    }
}
