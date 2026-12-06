using BoxBox.Browser;
using Xunit;

namespace BoxBox.Tests;

public sealed class BrowserAddressTests
{
    [Theory]
    [InlineData("http://localhost:5000", "http://localhost:5000/")]
    [InlineData("http://127.0.0.1:5123", "http://127.0.0.1:5123/")]
    [InlineData("http://192.168.1.20:5000", "http://192.168.1.20:5000/")]
    public void ChooseKeepsSpecificHost(string serverAddress, string expected) =>
        Assert.Equal(new Uri(expected), BrowserAddress.Choose([serverAddress]));

    [Theory]
    [InlineData("http://0.0.0.0:5000")]
    [InlineData("http://[::]:5000")]
    [InlineData("http://+:5000")]
    [InlineData("http://*:5000")]
    public void ChooseOpensLocalhostForWildcardHost(string serverAddress) =>
        Assert.Equal(new Uri("http://localhost:5000/"), BrowserAddress.Choose([serverAddress]));

    [Fact]
    public void ChoosePrefersHttpOverHttps() =>
        Assert.Equal(
            new Uri("http://localhost:5000/"),
            BrowserAddress.Choose(["https://localhost:5001", "http://localhost:5000"]));

    [Fact]
    public void ChooseFallsBackToHttps() =>
        Assert.Equal(new Uri("https://localhost:5001/"), BrowserAddress.Choose(["https://localhost:5001"]));

    [Theory]
    [InlineData]
    [InlineData("http://unix:/tmp/boxbox.sock")]
    public void ChooseReturnsNullWithoutTcpAddress(params string[] serverAddresses) =>
        Assert.Null(BrowserAddress.Choose(serverAddresses));
}
