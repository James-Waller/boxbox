using BoxBox.Domain.Models;
using Xunit;

namespace BoxBox.Domain.Tests;

public sealed class DriverTests
{
    [Fact]
    public void ToStringLeavesOutTheName()
    {
        Driver driver = new(
            Name: "Alex Testdriver",
            TeamName: "Haas",
            LiveryColour: new RgbColour(1, 2, 3),
            RaceNumber: 31,
            IsAiControlled: true,
            IsTelemetryVisible: false);

        string text = driver.ToString();

        Assert.DoesNotContain("Alex Testdriver", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Name =", text.Replace("TeamName =", "", StringComparison.Ordinal), StringComparison.Ordinal);
        Assert.Contains("TeamName = Haas", text, StringComparison.Ordinal);
        Assert.Contains("RaceNumber = 31", text, StringComparison.Ordinal);
    }

    [Fact]
    public void CarToStringLeavesOutItsDriversName()
    {
        Car car = new(CarIndex: 3) { Driver = new Driver("Alex Testdriver", null, null, null, IsAiControlled: false, IsTelemetryVisible: true) };

        Assert.DoesNotContain("Alex Testdriver", car.ToString(), StringComparison.Ordinal);
    }
}
