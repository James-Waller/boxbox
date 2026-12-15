using BoxBox.Browser;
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

    public IsolatedAppFactory()
    {
        File.WriteAllText(Path.Combine(_webRoot, "index.html"), IndexPage);
        File.WriteAllText(Path.Combine(_webRoot, "manifest.webmanifest"), WebManifest);
    }

    internal RecordingBrowserLauncher Launcher { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder
            .UseWebRoot(_webRoot)
            .UseSetting(WebHostDefaults.StaticWebAssetsKey, NoStaticWebAssetsManifest)
            .UseSetting("Telemetry:Port", AnyFreeTelemetryPort)
            .ConfigureTestServices(services => services.AddSingleton<IBrowserLauncher>(Launcher));

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing && Directory.Exists(_webRoot))
        {
            Directory.Delete(_webRoot, recursive: true);
        }
    }
}
