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
            LiveryColours: [new RgbColour(1, 2, 3)],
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
    public void DriversWithTheSameLiveryColoursAreEqual()
    {
        Driver driver = new("Alex Testdriver", "Haas", [new RgbColour(1, 2, 3), new RgbColour(4, 5, 6)], 31, IsAiControlled: true, IsTelemetryVisible: false);

        Driver sameValues = driver with { LiveryColours = [new RgbColour(1, 2, 3), new RgbColour(4, 5, 6)] };

        Assert.Equal(driver, sameValues);
        Assert.Equal(driver.GetHashCode(), sameValues.GetHashCode());
    }

    [Fact]
    public void DriversWithDifferentLiveryColoursAreNotEqual()
    {
        Driver driver = new("Alex Testdriver", "Haas", [new RgbColour(1, 2, 3)], 31, IsAiControlled: true, IsTelemetryVisible: false);

        Assert.NotEqual(driver, driver with { LiveryColours = [new RgbColour(1, 2, 3), new RgbColour(4, 5, 6)] });
        Assert.NotEqual(driver, driver with { LiveryColours = [] });
    }

    [Fact]
    public void CarToStringLeavesOutItsDriversName()
    {
        Car car = new(CarIndex: 3) { Driver = new Driver("Alex Testdriver", null, [], null, IsAiControlled: false, IsTelemetryVisible: true) };

        Assert.DoesNotContain("Alex Testdriver", car.ToString(), StringComparison.Ordinal);
    }
}
