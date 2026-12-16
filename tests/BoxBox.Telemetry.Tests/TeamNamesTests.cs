using BoxBox.Telemetry.Formats.Format2026;
using Xunit;

namespace BoxBox.Telemetry.Tests;

public sealed class TeamNamesTests
{
    public static TheoryData<ushort> TeamIdsFromSpecAppendix =>
    [
        0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 41, 104, 129, 142, 154, 155,
        185, 186, 187, 188, 189, 190, 191, 192, 193, 194,
        476, 477, 478, 479, 480, 481, 482, 483, 484, 485, 486,
        158, 159, 160, 161, 162, 163, 164, 165, 166, 167, 168,
        465, 466, 467, 468, 469, 470, 471, 472, 473, 474, 475,
        489, 490, 491, 492, 493, 494, 495, 496, 497, 498, 499,
    ];

    [Theory]
    [MemberData(nameof(TeamIdsFromSpecAppendix))]
    public void EveryTeamInTheSpecHasAName(ushort teamId) => Assert.False(string.IsNullOrWhiteSpace(TeamNames.TryFind(teamId)));

    [Fact]
    public void EachSeasonOfATeamHasTheSameName()
    {
        Assert.Equal(TeamNames.TryFind(8), TeamNames.TryFind(193));
        Assert.Equal(TeamNames.TryFind(8), TeamNames.TryFind(484));
        Assert.Equal(TeamNames.TryFind(158), TeamNames.TryFind(465));
        Assert.Equal(TeamNames.TryFind(158), TeamNames.TryFind(489));
    }
}
