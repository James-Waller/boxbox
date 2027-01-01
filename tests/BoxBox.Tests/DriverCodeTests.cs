using BoxBox.Feed;
using Xunit;

namespace BoxBox.Tests;

public sealed class DriverCodeTests
{
    [Theory]
    [InlineData("Alex Testdriver", "TES")]
    [InlineData("VERSTAPPEN", "VER")]
    [InlineData("Sergio Pérez", "PER")]
    [InlineData("Nico Hülkenberg", "HUL")]
    [InlineData("Pato O'Ward", "OWA")]
    [InlineData("  Lewis   Hamilton  ", "HAM")]
    [InlineData("Guanyu Zhou", "ZHO")]
    [InlineData("Alex Li", "LI")]
    [InlineData("Lando Norris #4", "NOR")]
    [InlineData("Guanyu 周", "GUA")]
    public void CodeIsTheFirstThreeLettersOfTheLastWordInCapitals(string name, string code) =>
        Assert.Equal(code, DriverCode.FromName(name));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("#4 -")]
    [InlineData("周冠宇")]
    public void NameWithNoUpperOrLowerCaseLettersHasNoCode(string? name) => Assert.Null(DriverCode.FromName(name));
}
