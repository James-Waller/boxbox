using System.Collections.Immutable;
using BoxBox.Domain.Updates;

namespace BoxBox.Domain.Models;

public sealed record Session(ulong SessionId, ImmutableArray<Car> Cars)
{
    public int? PlayerCarIndex { get; init; }

    public static Session Start(ulong sessionId) => new(sessionId, []);

    public Session Apply(SessionUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);

        if (update.SessionId != SessionId)
        {
            throw new ArgumentException($"The update is for session {update.SessionId}, not session {SessionId}", nameof(update));
        }

        return update.ApplyTo(this);
    }

    internal ImmutableArray<Car> GetCarSlots(int slotCount)
    {
        if (Cars.IsEmpty)
        {
            return [.. Enumerable.Range(0, slotCount).Select(carIndex => new Car(carIndex))];
        }

        if (slotCount != Cars.Length)
        {
            throw new ArgumentException($"The update has {slotCount} car slots, but session {SessionId} has {Cars.Length}", nameof(slotCount));
        }

        return Cars;
    }
}
