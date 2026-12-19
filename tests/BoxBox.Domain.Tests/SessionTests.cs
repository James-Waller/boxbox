using BoxBox.Domain.Models;
using BoxBox.Domain.Updates;
using Xunit;

namespace BoxBox.Domain.Tests;

public sealed class SessionTests
{
    private const ulong SessionId = 7;

    private static readonly RunningOrderEntry s_entry = new(
        Position: 4,
        PitStatus: PitStatus.InPitLane,
        ResultStatus: ResultStatus.Running,
        CurrentLap: new CurrentLap(Number: 12, DistanceM: 1_234.5f, TimeMs: 45_678, IsValid: false),
        Timing: new Timing(GapToCarAheadMs: 812, GapToLeaderMs: 9_431, LastLapTimeMs: 91_234),
        Penalties: new Penalties(TimePenaltyMs: 5_000, UnservedDriveThroughCount: 1, UnservedStopGoCount: 0, WarningCount: 2, CornerCuttingWarningCount: 1));

    private static readonly Driver s_driver = new(
        Name: "Alex Testdriver",
        TeamName: "Williams",
        LiveryColours: [new RgbColour(0, 90, 255)],
        RaceNumber: 23,
        IsAiControlled: false,
        IsTelemetryVisible: true);

    [Fact]
    public void StartedSessionHasNoCars()
    {
        Session session = Session.Start(SessionId);

        Assert.Equal(SessionId, session.SessionId);
        Assert.Empty(session.Cars);
    }

    [Fact]
    public void RunningOrderUpdateCopiesEveryFieldOntoTheCar()
    {
        Session session = Session.Start(SessionId).Apply(RunningOrder(null, s_entry));

        Car car = session.Cars[1];
        Assert.Equal(1, car.CarIndex);
        Assert.Equal(s_entry.Position, car.Position);
        Assert.Equal(s_entry.PitStatus, car.PitStatus);
        Assert.Equal(s_entry.ResultStatus, car.ResultStatus);
        Assert.Equal(s_entry.CurrentLap, car.CurrentLap);
        Assert.Equal(s_entry.Timing, car.Timing);
        Assert.Equal(s_entry.Penalties, car.Penalties);
        Assert.Null(car.Driver);
    }

    [Fact]
    public void RunningOrderUpdateSetsThePlayersCar()
    {
        Session session = Session.Start(SessionId).Apply(new RunningOrderUpdate(SessionId, [s_entry, s_entry], PlayerCarIndex: 1));

        Assert.Equal(1, session.PlayerCarIndex);
    }

    [Fact]
    public void DriversUpdateLeavesThePlayersCarAlone()
    {
        Session withPlayer = Session.Start(SessionId).Apply(new RunningOrderUpdate(SessionId, [s_entry], PlayerCarIndex: 0));

        Session session = withPlayer.Apply(Drivers(s_driver));

        Assert.Equal(0, session.PlayerCarIndex);
    }

    [Fact]
    public void NullRunningOrderEntryClearsEveryFieldButTheDriver()
    {
        Session session = Session.Start(SessionId)
            .Apply(RunningOrder(s_entry))
            .Apply(Drivers(s_driver))
            .Apply(RunningOrder([null]));

        Assert.Equal(new Car(CarIndex: 0) { Driver = s_driver }, session.Cars[0]);
    }

    [Fact]
    public void EmptySlotIsACarWithOnlyItsIndex()
    {
        Session session = Session.Start(SessionId).Apply(RunningOrder(null, null));

        Assert.Equal([new Car(0), new Car(1)], session.Cars);
    }

    [Fact]
    public void CarCanHaveARunningOrderBeforeItHasADriver()
    {
        Session session = Session.Start(SessionId).Apply(RunningOrder(s_entry));

        Assert.Equal(s_entry.Position, session.Cars[0].Position);
        Assert.Null(session.Cars[0].Driver);
    }

    [Fact]
    public void DriversUpdateLeavesTheRunningOrderAlone()
    {
        Session withRunningOrder = Session.Start(SessionId).Apply(RunningOrder(s_entry));

        Session session = withRunningOrder.Apply(Drivers(s_driver));

        Assert.Equal(withRunningOrder.Cars[0] with { Driver = s_driver }, session.Cars[0]);
    }

    [Fact]
    public void RunningOrderUpdateLeavesTheDriverAlone()
    {
        Session withDriver = Session.Start(SessionId).Apply(Drivers(s_driver));

        Session session = withDriver.Apply(RunningOrder(s_entry));

        Assert.Same(s_driver, session.Cars[0].Driver);
    }

    [Fact]
    public void NullDriverClearsTheDriver()
    {
        Session session = Session.Start(SessionId).Apply(Drivers(s_driver)).Apply(Drivers([null]));

        Assert.Null(session.Cars[0].Driver);
    }

    [Fact]
    public void SessionHasASlotForEveryCarInTheUpdate()
    {
        Session session = Session.Start(SessionId).Apply(Drivers(s_driver, null, null));

        Assert.Equal([0, 1, 2], session.Cars.Select(car => car.CarIndex));
    }

    [Fact]
    public void ApplyingLeavesTheOriginalSessionUnchanged()
    {
        Session original = Session.Start(SessionId).Apply(RunningOrder(s_entry));

        original.Apply(RunningOrder([null]));

        Assert.Equal(s_entry.Position, original.Cars[0].Position);
    }

    [Fact]
    public void UpdateForAnotherSessionIsRefused()
    {
        Session session = Session.Start(SessionId);

        Assert.Throws<ArgumentException>(() => session.Apply(new DriversUpdate(SessionId + 1, [])));
    }

    [Fact]
    public void UpdateAppliesItself()
    {
        Session session = Session.Start(SessionId);
        Session applied = new(SessionId, [new Car(9)]);

        Assert.Same(applied, session.Apply(new FixedResultUpdate(SessionId, applied)));
    }

    [Fact]
    public void FirstUpdateSetsTheNumberOfCarSlots()
    {
        Session session = Session.Start(SessionId).Apply(RunningOrder(s_entry, null, null));

        Assert.Equal(3, session.Cars.Length);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void RunningOrderUpdateWithADifferentNumberOfCarSlotsIsRefused(int slotCount)
    {
        Session session = Session.Start(SessionId).Apply(Drivers(s_driver, null));

        Assert.Throws<ArgumentException>(() => session.Apply(RunningOrder([.. Enumerable.Repeat(s_entry, slotCount)])));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void DriversUpdateWithADifferentNumberOfCarSlotsIsRefused(int slotCount)
    {
        Session session = Session.Start(SessionId).Apply(RunningOrder(s_entry, null));

        Assert.Throws<ArgumentException>(() => session.Apply(Drivers([.. Enumerable.Repeat(s_driver, slotCount)])));
    }

    private static RunningOrderUpdate RunningOrder(params RunningOrderEntry?[] entries) => new(SessionId, [.. entries], PlayerCarIndex: null);

    private static DriversUpdate Drivers(params Driver?[] drivers) => new(SessionId, [.. drivers]);

    private sealed record FixedResultUpdate(ulong SessionId, Session Result) : SessionUpdate(SessionId)
    {
        protected override Session ApplyTo(Session session) => Result;
    }
}
