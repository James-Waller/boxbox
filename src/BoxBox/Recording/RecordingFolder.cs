using System.Globalization;

namespace BoxBox.Recording;

internal sealed class RecordingFolder
{
    private const string UnsavedFolderName = "Unsaved";

    private const string FolderNameFormat = "yyyy-MM-dd HH-mm-ss";

    private readonly string _unsavedPath;

    private readonly TimeProvider _time;

    public RecordingFolder()
        : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BoxBox", "Recordings"), TimeProvider.System)
    {
    }

    internal RecordingFolder(string recordingsPath, TimeProvider time)
    {
        _unsavedPath = Path.Combine(recordingsPath, UnsavedFolderName);
        _time = time;
    }

    public string Create()
    {
        string startedAt = _time.GetLocalNow().ToString(FolderNameFormat, CultureInfo.InvariantCulture);

        for (int copy = 1; ; copy++)
        {
            string folder = Path.Combine(_unsavedPath, copy == 1 ? startedAt : $"{startedAt} ({copy})");

            if (!Directory.Exists(folder))
            {
                return Directory.CreateDirectory(folder).FullName;
            }
        }
    }
}
