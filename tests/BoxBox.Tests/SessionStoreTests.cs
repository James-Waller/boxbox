using BoxBox.Domain.Models;
using BoxBox.Domain.Updates;
using BoxBox.Live;
using Xunit;

namespace BoxBox.Tests;

public sealed class SessionStoreTests
{
    private static readonly Driver s_driver = new("Alex Testdriver", "Alpine", null, 10, IsAiControlled: false, IsTelemetryVisible: true);

    private readonly SessionStore _store = new();

    [Fact]
    public void ThereIsNoSessionBeforeTheFirstUpdate() => Assert.Null(_store.Current);

    [Fact]
    public void FirstUpdateStartsASession()
    {
        _store.Apply(new DriversUpdate(SessionId: 1, [s_driver]));

        Assert.Equal(1UL, _store.Current?.SessionId);
        Assert.Same(s_driver, Assert.Single(_store.Current!.Cars).Driver);
    }

    [Fact]
    public void UpdateForTheSameSessionMergesIntoIt()
    {
        _store.Apply(new DriversUpdate(SessionId: 1, [s_driver]));

        _store.Apply(new RunningOrderUpdate(SessionId: 1, [null]));

        Assert.Same(s_driver, _store.Current!.Cars[0].Driver);
    }

    [Fact]
    public void UpdateWithANewSessionIdStartsAFreshSession()
    {
        _store.Apply(new DriversUpdate(SessionId: 1, [s_driver, s_driver]));

        _store.Apply(new RunningOrderUpdate(SessionId: 2, [null]));

        Assert.Equal(new Session(2, [new Car(0)]), _store.Current, SessionComparer.Instance);
    }

    [Fact]
    public void ReaderKeepsTheSessionItTookWhileTheStoreMovesOn()
    {
        _store.Apply(new DriversUpdate(SessionId: 1, [s_driver]));
        Session taken = _store.Current!;

        _store.Apply(new DriversUpdate(SessionId: 1, [null]));

        Assert.Same(s_driver, taken.Cars[0].Driver);
        Assert.Null(_store.Current!.Cars[0].Driver);
    }

    private sealed class SessionComparer : IEqualityComparer<Session?>
    {
        public static readonly SessionComparer Instance = new();

        public bool Equals(Session? x, Session? y) =>
            x?.SessionId == y?.SessionId && (x?.Cars ?? []).SequenceEqual(y?.Cars ?? []);

        public int GetHashCode(Session? obj) => obj?.SessionId.GetHashCode() ?? 0;
    }
}
