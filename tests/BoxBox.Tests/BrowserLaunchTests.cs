using BoxBox.Tests.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace BoxBox.Tests;

public sealed class BrowserLaunchTests
{
    private static readonly TimeSpan s_launchPatience = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task StartOutsideDevelopmentOpensBrowserAtBoundAddressAsync()
    {
        using KestrelFactory factory = new(Environments.Production);

        factory.StartServer();
        await factory.Launcher.Opened.WaitAsync(s_launchPatience, TestContext.Current.CancellationToken);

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

    private sealed class KestrelFactory : IsolatedAppFactory
    {
        private readonly string _environment;

        public KestrelFactory(string environment)
        {
            _environment = environment;
            // Workaround: UseKestrel(0) throws if the app starts before the factory sets the port, so the port comes from the urls setting instead: https://github.com/dotnet/aspnetcore/issues/70662
            UseKestrel();
        }

        public ICollection<string> ServerAddresses =>
            Services.GetRequiredService<IServer>().Features.GetRequiredFeature<IServerAddressesFeature>().Addresses;

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder
                .UseEnvironment(_environment)
                .UseSetting(WebHostDefaults.ServerUrlsKey, "http://127.0.0.1:0");
        }
    }
}
