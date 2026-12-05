using BoxBox.Browser;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace BoxBox.Tests;

public sealed class BrowserLaunchTests
{
    [Fact]
    public void StartOutsideDevelopmentOpensBrowserAtBoundAddress()
    {
        using KestrelFactory factory = new(Environments.Production);

        factory.StartServer();

        Uri boundAddress = new(Assert.Single(factory.ServerAddresses));
        Uri openedAddress = Assert.Single(factory.Launcher.OpenedAddresses);
        Assert.NotEqual(0, boundAddress.Port);
        Assert.Equal(boundAddress.Port, openedAddress.Port);
        Assert.Equal(Uri.UriSchemeHttp, openedAddress.Scheme);
    }

    [Fact]
    public void StartInDevelopmentDoesNotOpenBrowser()
    {
        using KestrelFactory factory = new(Environments.Development);

        factory.StartServer();

        Assert.Empty(factory.Launcher.OpenedAddresses);
    }

    private sealed class KestrelFactory : WebApplicationFactory<Program>
    {
        private readonly string _environment;

        public KestrelFactory(string environment)
        {
            _environment = environment;
            UseKestrel(0);
        }

        public RecordingBrowserLauncher Launcher { get; } = new();

        public ICollection<string> ServerAddresses =>
            Services.GetRequiredService<IServer>().Features.GetRequiredFeature<IServerAddressesFeature>().Addresses;

        protected override void ConfigureWebHost(IWebHostBuilder builder) =>
            builder
                .UseEnvironment(_environment)
                .ConfigureTestServices(services => services.AddSingleton<IBrowserLauncher>(Launcher));
    }
}
