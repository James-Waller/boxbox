using System.Collections.Immutable;
using BoxBox.Domain.Models;

namespace BoxBox.Domain.Updates;

public sealed record RunningOrderUpdate(ulong SessionId, ImmutableArray<RunningOrderEntry?> Entries, int? PlayerCarIndex) : SessionUpdate(SessionId)
{
    protected internal override Session ApplyTo(Session session)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session with
        {
            Cars = [.. session.GetCarSlots(Entries.Length).Select((car, carIndex) => ApplyEntry(car, Entries[carIndex]))],
            PlayerCarIndex = PlayerCarIndex,
        };
    }

    private static Car ApplyEntry(Car car, RunningOrderEntry? entry) =>
        car with
        {
            Position = entry?.Position,
            PitStatus = entry?.PitStatus,
            ResultStatus = entry?.ResultStatus,
            CurrentLap = entry?.CurrentLap,
            Timing = entry?.Timing,
            Penalties = entry?.Penalties,
        };
}
