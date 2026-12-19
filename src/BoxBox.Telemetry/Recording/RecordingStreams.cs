namespace BoxBox.Telemetry.Recording;

internal sealed record RecordingStreams(Stream Telemetry, Stream Identity)
{
    public static RecordingStreams Create(string folder)
    {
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
}
