using System.Collections.Immutable;
using BoxBox.Domain.Models;

namespace BoxBox.Domain.Updates;

public sealed record DriversUpdate(ulong SessionId, ImmutableArray<Driver?> Drivers) : SessionUpdate(SessionId)
{
    protected internal override Session ApplyTo(Session session)
    {
        ArgumentNullException.ThrowIfNull(session);

        return session with
        {
            Cars = [.. session.GetCarSlots(Drivers.Length).Select((car, carIndex) => car with { Driver = Drivers[carIndex] })],
        };
    }
}
