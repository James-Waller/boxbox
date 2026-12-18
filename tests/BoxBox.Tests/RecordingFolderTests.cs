using BoxBox.Recording;
using BoxBox.Telemetry;
using Xunit;

namespace BoxBox.Tests;

public sealed class RecordingFolderTests : IDisposable
{
    private static readonly DateTimeOffset s_startedAtUtc = new(2026, 12, 18, 11, 30, 12, TimeSpan.Zero);

    private readonly string _root = Directory.CreateTempSubdirectory("boxbox-recordings-").FullName;

    private readonly RecordingFolder _folder;

    public RecordingFolderTests() =>
        _folder = new RecordingFolder(_root, new FixedTimeProvider(s_startedAtUtc, TimeZoneInfo.CreateCustomTimeZone("UTC+8", TimeSpan.FromHours(8), "UTC+8", "UTC+8")));

    [Fact]
    public void RecordingGetsAFolderNamedForItsLocalStartTimeHoldingBothFiles()
    {
        OpenAndClose();

        string folder = Assert.Single(Directory.GetDirectories(_root));
        Assert.Equal("2026-12-18 19-30-12", Path.GetFileName(folder));
        Assert.Equal(
            [RecordingFileNames.Identity, RecordingFileNames.Telemetry],
            Directory.GetFiles(folder).Select(Path.GetFileName).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void RecordingsStartedInTheSameSecondAreNumbered()
    {
        OpenAndClose();
        OpenAndClose();
        OpenAndClose();

        Assert.Equal(
            ["2026-12-18 19-30-12", "2026-12-18 19-30-12 (2)", "2026-12-18 19-30-12 (3)"],
            Directory.GetDirectories(_root).Select(Path.GetFileName).Order(StringComparer.Ordinal));
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private void OpenAndClose()
    {
        RecordingStreams streams = _folder.Open();
        streams.Telemetry.Dispose();
        streams.Identity.Dispose();
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow, TimeZoneInfo localTimeZone) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => localTimeZone;

        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
