using BoxBox.Domain.Changes;
using BoxBox.Domain.Models;
using BoxBox.Domain.Updates;
using BoxBox.Live;
using Xunit;

namespace BoxBox.Tests;

public sealed class SessionStoreTests
{
    private static readonly Driver s_driver = new("Alex Testdriver", "Alpine", [], 10, IsAiControlled: false, IsTelemetryVisible: true);

    private readonly SessionStore _store = new();

    [Fact]
    public void ThereIsNoSessionBeforeOneStarts() => Assert.Null(_store.Current);

    [Fact]
    public void SessionStartStartsASession()
    {
        _store.Apply(new SessionStart(SessionId: 1));

        Assert.Equal(new Session(1, []), _store.Current, SessionComparer.Instance);
    }

    [Fact]
    public void UpdateBeforeAnySessionStartedIsRefused()
    {
        Assert.Throws<InvalidOperationException>(() => _store.Apply(new DriversUpdate(SessionId: 1, [s_driver])));

        Assert.Null(_store.Current);
    }

    [Fact]
    public void UpdateForTheSameSessionMergesIntoIt()
    {
        _store.Apply(new SessionStart(SessionId: 1));
        _store.Apply(new DriversUpdate(SessionId: 1, [s_driver]));

        _store.Apply(new RunningOrderUpdate(SessionId: 1, [null], PlayerCarIndex: null));

        Assert.Same(s_driver, _store.Current!.Cars[0].Driver);
    }

    [Fact]
    public void UpdateForAnotherSessionIsRefused()
    {
        _store.Apply(new SessionStart(SessionId: 1));
        _store.Apply(new DriversUpdate(SessionId: 1, [s_driver]));

        Assert.Throws<ArgumentException>(() => _store.Apply(new RunningOrderUpdate(SessionId: 2, [null], PlayerCarIndex: null)));

        Assert.Equal(1UL, _store.Current!.SessionId);
        Assert.Same(s_driver, _store.Current.Cars[0].Driver);
    }

    [Fact]
    public void SessionStartReplacesTheCurrentSession()
    {
        _store.Apply(new SessionStart(SessionId: 1));
        _store.Apply(new DriversUpdate(SessionId: 1, [s_driver, s_driver]));

        _store.Apply(new SessionStart(SessionId: 2));

        Assert.Equal(new Session(2, []), _store.Current, SessionComparer.Instance);
    }

    [Fact]
    public void ReaderKeepsTheSessionItTookWhileTheStoreMovesOn()
    {
        _store.Apply(new SessionStart(SessionId: 1));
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
