using System.Globalization;
using BoxBox.Telemetry;

namespace BoxBox.Recording;

internal sealed class RecordingFolder
{
    private const string FolderNameFormat = "yyyy-MM-dd HH-mm-ss";

    private readonly string _rootPath;

    private readonly TimeProvider _time;

    public RecordingFolder()
        : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BoxBox", "Recordings"), TimeProvider.System)
    {
    }

    internal RecordingFolder(string rootPath, TimeProvider time)
    {
        _rootPath = rootPath;
        _time = time;
    }

    public RecordingStreams Open()
    {
        string folder = CreateFolder(_time.GetLocalNow().ToString(FolderNameFormat, CultureInfo.InvariantCulture));
        FileStream telemetry = CreateFile(folder, RecordingFileNames.Telemetry);

        try
        {
            return new RecordingStreams(telemetry, CreateFile(folder, RecordingFileNames.Identity));
        }
        catch
        {
            telemetry.Dispose();
            throw;
        }
    }

    private static FileStream CreateFile(string folder, string fileName) =>
        new(Path.Combine(folder, fileName), FileMode.CreateNew, FileAccess.Write, FileShare.Read);

    private string CreateFolder(string startedAt)
    {
        for (int copy = 1; ; copy++)
        {
            string folder = Path.Combine(_rootPath, copy == 1 ? startedAt : $"{startedAt} ({copy})");

            if (!Directory.Exists(folder))
            {
                return Directory.CreateDirectory(folder).FullName;
            }
        }
    }
}
