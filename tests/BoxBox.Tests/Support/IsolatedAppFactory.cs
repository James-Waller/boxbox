using BoxBox.Browser;
using BoxBox.Recording;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace BoxBox.Tests.Support;

public class IsolatedAppFactory : WebApplicationFactory<Program>
{
    public const string IndexPage = "<!doctype html><title>Stub web client</title>";

    public const string WebManifest = """{ "name": "Stub web client" }""";

    private const string NoStaticWebAssetsManifest = "";

    private const string AnyFreeTelemetryPort = "0";

    private readonly string _webRoot = Directory.CreateTempSubdirectory("boxbox-wwwroot-").FullName;

    private readonly string _recordingsRoot = Directory.CreateTempSubdirectory("boxbox-recordings-").FullName;

    public IsolatedAppFactory()
    {
        File.WriteAllText(Path.Combine(_webRoot, "index.html"), IndexPage);
        File.WriteAllText(Path.Combine(_webRoot, "manifest.webmanifest"), WebManifest);
    }

    internal RecordingBrowserLauncher Launcher { get; } = new();

    internal IReadOnlyList<string> RecordingFolders =>
        Directory.Exists(Path.Combine(_recordingsRoot, "Unsaved")) ? Directory.GetDirectories(Path.Combine(_recordingsRoot, "Unsaved")) : [];

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder
            .UseWebRoot(_webRoot)
            .UseSetting(WebHostDefaults.StaticWebAssetsKey, NoStaticWebAssetsManifest)
            .UseSetting("Telemetry:Port", AnyFreeTelemetryPort)
            .ConfigureTestServices(services => services
                .AddSingleton<IBrowserLauncher>(Launcher)
                .AddSingleton(new RecordingFolder(_recordingsRoot, TimeProvider.System)));

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (!disposing)
        {
            return;
        }

        foreach (string folder in (string[])[_webRoot, _recordingsRoot])
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }
}
