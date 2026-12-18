using System.Diagnostics;
using BoxBox.Domain.Updates;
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
        IReadOnlyList<SessionUpdate> updates = await ReplayAsync(s_race, withIdentity: true);

        Assert.Collection(
            updates,
            update => Assert.Equal(new SessionStartedUpdate(s_header.SessionUid), update),
            update => Assert.Equal(3, Assert.IsType<RunningOrderUpdate>(update).Entries[0]?.Position),
            update => Assert.Equal((Name, "Williams", 23), DriverOf(update)));
    }

    [Fact]
    public async Task WithoutTheIdentityFileReplayedNamesAreEmptyAsync()
    {
        IReadOnlyList<SessionUpdate> updates = await ReplayAsync(s_race, withIdentity: false);

        Assert.Equal((null, "Williams", 23), DriverOf(updates[2]));
    }

    [Fact]
    public async Task RecordedPaceTakesAtLeastAsLongAsTheRecordingAsync()
    {
        TimeSpan span = TimeSpan.FromMilliseconds(300);
        RecordingFiles files = RecordingFiles.Write(
            Guid.NewGuid(),
            [.. new[] { TimeSpan.Zero, span / 2, span }.Select(elapsed => new ArrivedPacket(elapsed, SpecPacketBuilder.BuildHeader(s_header)))]);
        using MemoryStream telemetry = new(files.Telemetry);
        using TelemetryReplay replay = new(telemetry, null);
        Stopwatch stopwatch = Stopwatch.StartNew();

        int count = await replay.ReadPacketsAsync(ReplayPace.Recorded, TestContext.Current.CancellationToken).CountAsync(TestContext.Current.CancellationToken);

        Assert.Equal(3, count);
        Assert.True(stopwatch.Elapsed >= span, $"Replay took {stopwatch.Elapsed}");
    }

    private static async Task<IReadOnlyList<SessionUpdate>> ReplayAsync(RecordingFiles files, bool withIdentity)
    {
        using MemoryStream telemetry = new(files.Telemetry);
        using MemoryStream? identity = withIdentity ? new(files.Identity) : null;
        using TelemetryReplay replay = new(telemetry, identity);

        return await replay.ReadUpdatesAsync(ReplayPace.AsFastAsPossible, TestContext.Current.CancellationToken).ToListAsync(TestContext.Current.CancellationToken);
    }

    private static (string? Name, string? TeamName, int? RaceNumber) DriverOf(SessionUpdate update) =>
        Assert.IsType<DriversUpdate>(update).Drivers[0] is { } driver ? (driver.Name, driver.TeamName, driver.RaceNumber) : default;
}
