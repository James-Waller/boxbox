using BoxBox.Recording;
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
    public void RecordingGetsAnUnsavedFolderNamedForItsLocalStartTime()
    {
        string folder = _folder.Create();

        Assert.Equal(Path.Combine(_root, "Unsaved", "2026-12-18 19-30-12"), folder);
        Assert.True(Directory.Exists(folder));
    }

    [Fact]
    public void RecordingsStartedInTheSameSecondAreNumbered()
    {
        string[] folders = [_folder.Create(), _folder.Create(), _folder.Create()];

        Assert.Equal(["2026-12-18 19-30-12", "2026-12-18 19-30-12 (2)", "2026-12-18 19-30-12 (3)"], folders.Select(Path.GetFileName));
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private sealed class FixedTimeProvider(DateTimeOffset utcNow, TimeZoneInfo localTimeZone) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => localTimeZone;

        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
