using System.Diagnostics;
using BoxBox.Domain.Changes;
using BoxBox.Domain.Updates;
using BoxBox.Telemetry.Replaying;
using BoxBox.Telemetry.Testing;
using BoxBox.Telemetry.Tests.Support;
using Xunit;

namespace BoxBox.Telemetry.Tests;

public sealed class TelemetryReplayTests
{
    private const string Name = "Alex Testdriver";

    private static readonly HeaderFields s_header = new() { SessionUid = 0x0123_4567_89AB_CDEF };

    private static readonly RecordingFiles s_race = RecordingFiles.Write(
        SpecPacketBuilder.BuildLapData(s_header, [new() { CarPosition = 3 }]),
        SpecPacketBuilder.BuildParticipants(s_header, 1, [new() { Name = Name, TeamId = 3, RaceNumber = 23 }]));

    [Fact]
    public async Task ReplayStartsTheSessionThenRoutesEveryPacketThroughTheParsersAsync()
    {
        IReadOnlyList<SessionChange> changes = await ReplayAsync(s_race, withIdentity: true);

        Assert.Collection(
            changes,
            change => Assert.Equal(new SessionStart(s_header.SessionUid), change.Value),
            change => Assert.Equal(3, Assert.IsType<RunningOrderUpdate>(change.Value).Entries[0]?.Position),
            change => Assert.Equal((Name, "Williams", 23), DriverOf(change)));
    }

    [Fact]
    public async Task WithoutTheIdentityFileReplayedNamesAreEmptyAsync()
    {
        IReadOnlyList<SessionChange> changes = await ReplayAsync(s_race, withIdentity: false);

        Assert.Equal((null, "Williams", 23), DriverOf(changes[2]));
    }

    [Fact]
    public async Task RecordedPaceTakesAtLeastAsLongAsTheRecordingAsync()
    {
        TimeSpan span = TimeSpan.FromMilliseconds(300);
        RecordingFiles files = RecordingFiles.Write(
            Guid.NewGuid(),
            [.. new[] { TimeSpan.Zero, span / 2, span }.Select(elapsed => new ArrivedPacket(elapsed, SpecPacketBuilder.BuildHeader(s_header)))]);
        using TelemetryReplay replay = new(new MemoryStream(files.Telemetry), null);
        Stopwatch stopwatch = Stopwatch.StartNew();

        int count = await replay.ReadPacketsAsync(ReplayPace.Recorded, TestContext.Current.CancellationToken).CountAsync(TestContext.Current.CancellationToken);

        Assert.Equal(3, count);
        Assert.True(stopwatch.Elapsed >= span, $"Replay took {stopwatch.Elapsed}");
    }

    private static async Task<IReadOnlyList<SessionChange>> ReplayAsync(RecordingFiles files, bool withIdentity)
    {
        using TelemetryReplay replay = new(new MemoryStream(files.Telemetry), withIdentity ? new MemoryStream(files.Identity) : null);

        return await replay.ReadChangesAsync(ReplayPace.AsFastAsPossible, TestContext.Current.CancellationToken).ToListAsync(TestContext.Current.CancellationToken);
    }

    private static (string? Name, string? TeamName, int? RaceNumber) DriverOf(SessionChange change) =>
        Assert.IsType<DriversUpdate>(change.Value).Drivers[0] is { } driver ? (driver.Name, driver.TeamName, driver.RaceNumber) : default;
}
