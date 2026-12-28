namespace BoxBox.Feed;

internal sealed record LiveState(RunningOrderSnapshot Snapshot, DriverList Drivers, ListenerStatus ListenerStatus);
