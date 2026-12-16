using System.Collections.Immutable;

namespace BoxBox.Domain;

public sealed record Session(ulong SessionId, ImmutableArray<Car> Cars)
{
    private delegate Car ApplyPart<TPart>(Car car, TPart part);

    public static Session Start(ulong sessionId) => new(sessionId, []);

    public Session Apply(SessionUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);

        if (update.SessionId != SessionId)
        {
            throw new ArgumentException($"The update is for session {update.SessionId}, not session {SessionId}", nameof(update));
        }

        return update switch
        {
            RunningOrderUpdate runningOrder => this with { Cars = ApplyEach(runningOrder.Entries, ApplyRunningOrderEntry) },
            DriversUpdate drivers => this with { Cars = ApplyEach(drivers.Drivers, static (car, driver) => car with { Driver = driver }) },
            _ => throw new ArgumentException($"{update.GetType().Name} isn't an update a session can apply", nameof(update)),
        };
    }

    private static Car ApplyRunningOrderEntry(Car car, RunningOrderEntry? entry) =>
        car with
        {
            Position = entry?.Position,
            PitStatus = entry?.PitStatus,
            ResultStatus = entry?.ResultStatus,
            CurrentLap = entry?.CurrentLap,
            Timing = entry?.Timing,
            Penalties = entry?.Penalties,
        };

    private ImmutableArray<Car> ApplyEach<TPart>(ImmutableArray<TPart> partsByCarIndex, ApplyPart<TPart> applyPart)
    {
        int slotCount = Math.Max(Cars.Length, partsByCarIndex.Length);
        ImmutableArray<Car>.Builder cars = ImmutableArray.CreateBuilder<Car>(slotCount);

        for (int carIndex = 0; carIndex < slotCount; carIndex++)
        {
            Car car = carIndex < Cars.Length ? Cars[carIndex] : new Car(carIndex);
            cars.Add(carIndex < partsByCarIndex.Length ? applyPart(car, partsByCarIndex[carIndex]) : car);
        }

        return cars.MoveToImmutable();
    }
}
