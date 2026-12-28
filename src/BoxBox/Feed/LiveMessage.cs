namespace BoxBox.Feed;

internal sealed record LiveMessage(RunningOrderSnapshot Snapshot, DriverList? Drivers, ListenerStatus? ListenerStatus)
{
    public static LiveMessage? TryCreate(LiveState? sent, LiveState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        DriverList? drivers = ReferenceEquals(state.Drivers, sent?.Drivers) ? null : state.Drivers;
        ListenerStatus? listenerStatus = state.ListenerStatus == sent?.ListenerStatus ? null : state.ListenerStatus;

        if (ReferenceEquals(state.Snapshot, sent?.Snapshot) && drivers is null && listenerStatus is null)
        {
            return null;
        }

        return new LiveMessage(state.Snapshot, drivers, listenerStatus);
    }
}
