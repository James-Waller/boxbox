using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;

namespace BoxBox.Browser;

internal sealed partial class BrowserLaunchService(
    IServer server,
    IHostApplicationLifetime lifetime,
    IBrowserLauncher launcher,
    ILogger<BrowserLaunchService> logger) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        lifetime.ApplicationStarted.Register(OpenWebClient);

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private void OpenWebClient()
    {
        ICollection<string> serverAddresses =
            server.Features.Get<IServerAddressesFeature>()?.Addresses ?? [];

        if (BrowserAddress.Choose(serverAddresses) is not Uri address)
        {
            LogNoAddress(logger);
            return;
        }

        try
        {
            launcher.Open(address);
        }
        catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            LogOpenFailed(logger, exception, address);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "No address to open the web client at")]
    private static partial void LogNoAddress(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Couldn't open a browser. Open {Address} to see BoxBox")]
    private static partial void LogOpenFailed(ILogger logger, Exception exception, Uri address);
}
