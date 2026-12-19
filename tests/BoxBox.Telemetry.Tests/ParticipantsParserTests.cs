using BoxBox.Domain.Models;
using BoxBox.Domain.Updates;
using BoxBox.Telemetry.Formats.Format2026;
using BoxBox.Telemetry.Testing;
using Xunit;

namespace BoxBox.Telemetry.Tests;

public sealed class ParticipantsParserTests
{
    private const ulong SessionUid = 0x0FED_CBA9_8765_4321;

    private readonly Format2026Parser _parser = new();

    private readonly List<ReadFailedEventArgs> _failures = [];

    [Fact]
    public void EveryFieldReachesTheDriver()
    {
        ParticipantFields participant = new()
        {
            AiControlled = 0,
            TeamId = 484,
            RaceNumber = 81,
            Name = "Alex Testdriver",
            YourTelemetry = 1,
            NumColours = 2,
            LiveryColours = [new(255, 128, 0), new(10, 20, 30)],
        };

        DriversUpdate update = Parse(new HeaderFields { PlayerCarIndex = 9 }, numActiveCars: 1, participant);

        Assert.Equal(SessionUid, update.SessionId);
        Assert.Equal(SpecPacketBuilder.MaxCarsFromSpecConstants, update.Drivers.Length);
        Assert.Equal(
            new Driver(
                Name: "Alex Testdriver",
                TeamName: "McLaren",
                LiveryColours: [new RgbColour(255, 128, 0), new RgbColour(10, 20, 30)],
                RaceNumber: 81,
                IsAiControlled: false,
                IsTelemetryVisible: true),
            update.Drivers[0]);
        Assert.Empty(_failures);
    }

    [Fact]
    public void SlotsBeyondTheActiveCarsHaveNoDriver()
    {
        ParticipantFields named = new() { Name = "Sam Placeholder" };

        DriversUpdate update = Parse(new HeaderFields(), numActiveCars: 2, named, named, named);

        Assert.NotNull(update.Drivers[0]);
        Assert.NotNull(update.Drivers[1]);
        Assert.All(update.Drivers.Skip(2), Assert.Null);
    }

    [Fact]
    public void MoreActiveCarsThanSlotsIsReportedAndEverySlotIsRead()
    {
        DriversUpdate update = Parse(new HeaderFields(), numActiveCars: 30, [.. Enumerable.Repeat(new ParticipantFields(), SpecPacketBuilder.MaxCarsFromSpecConstants)]);

        Assert.All(update.Drivers, driver => Assert.NotNull(driver));
        ReadFailedEventArgs failure = Assert.Single(_failures);
        Assert.Equal(ReadFailure.UnknownValue, failure.Failure);
        Assert.Equal("m_numActiveCars", failure.FieldName);
        Assert.Equal("30", failure.FieldValue);
    }

    [Theory]
    [InlineData("Alex Testdriver")]
    [InlineData("Zoë Exämple-Ñandú")]
    [InlineData("测试车手")]
    public void NameIsDecodedAsUtf8(string name)
    {
        DriversUpdate update = Parse(new HeaderFields(), numActiveCars: 1, new ParticipantFields { Name = name });

        Assert.Equal(name, update.Drivers[0]!.Name);
    }

    [Fact]
    public void NameFillingTheWholeFieldIsReadToTheEnd()
    {
        string truncated = $"{new string('Q', 29)}…";

        DriversUpdate update = Parse(new HeaderFields(), numActiveCars: 1, new ParticipantFields { Name = truncated });

        Assert.Equal(truncated, update.Drivers[0]!.Name);
    }

    [Fact]
    public void EmptyNameIsNull()
    {
        DriversUpdate update = Parse(new HeaderFields(), numActiveCars: 1, new ParticipantFields { Name = "" });

        Assert.Null(update.Drivers[0]!.Name);
    }

    [Theory]
    [InlineData(0, "Mercedes")]
    [InlineData(185, "Mercedes")]
    [InlineData(476, "Mercedes")]
    [InlineData(6, "Racing Bulls")]
    [InlineData(9, "Sauber")]
    [InlineData(485, "Audi")]
    [InlineData(486, "Cadillac")]
    [InlineData(154, "APXGP")]
    [InlineData(499, "Invicta")]
    public void TeamIdIsLookedUpAsTheTeamsName(ushort teamId, string expected)
    {
        DriversUpdate update = Parse(new HeaderFields(), numActiveCars: 1, new ParticipantFields { TeamId = teamId });

        Assert.Equal(expected, update.Drivers[0]!.TeamName);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(300)]
    [InlineData(65535)]
    public void UnknownTeamIdIsNull(ushort teamId)
    {
        DriversUpdate update = Parse(new HeaderFields(), numActiveCars: 1, new ParticipantFields { TeamId = teamId });

        Assert.Null(update.Drivers[0]!.TeamName);
        Assert.Empty(_failures);
    }

    [Fact]
    public void NoLiveryColoursMeansAnEmptyList()
    {
        DriversUpdate update = Parse(new HeaderFields(), numActiveCars: 1, new ParticipantFields { NumColours = 0, LiveryColours = [new(1, 2, 3)] });

        Assert.Empty(update.Drivers[0]!.LiveryColours);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(3, 3)]
    [InlineData(4, 4)]
    [InlineData(7, 4)]
    public void EveryValidLiveryColourIsReadInOrder(byte numColours, int expectedCount)
    {
        RgbColour[] colours = [new(1, 2, 3), new(4, 5, 6), new(7, 8, 9), new(10, 11, 12)];
        ParticipantFields participant = new() { NumColours = numColours, LiveryColours = [.. colours.Select(colour => new LiveryColourFields(colour.Red, colour.Green, colour.Blue))] };

        DriversUpdate update = Parse(new HeaderFields(), numActiveCars: 1, participant);

        Assert.Equal(colours.Take(expectedCount), update.Drivers[0]!.LiveryColours);
    }

    [Fact]
    public void RaceNumberZeroIsNull()
    {
        DriversUpdate update = Parse(new HeaderFields(), numActiveCars: 1, new ParticipantFields { RaceNumber = 0 });

        Assert.Null(update.Drivers[0]!.RaceNumber);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(2, true)]
    public void AnyNonZeroAiFlagMeansAi(byte aiControlled, bool expected)
    {
        DriversUpdate update = Parse(new HeaderFields(), numActiveCars: 1, new ParticipantFields { AiControlled = aiControlled });

        Assert.Equal(expected, update.Drivers[0]!.IsAiControlled);
    }

    [Theory]
    [InlineData(0, 5, 255, false)]
    [InlineData(1, 5, 255, true)]
    [InlineData(2, 5, 255, true)]
    [InlineData(0, 0, 255, true)]
    [InlineData(0, 5, 0, true)]
    public void TelemetryIsVisibleWhenPublicOrThePlayersOwnCar(byte yourTelemetry, byte playerCarIndex, byte secondaryPlayerCarIndex, bool expected)
    {
        HeaderFields header = new() { PlayerCarIndex = playerCarIndex, SecondaryPlayerCarIndex = secondaryPlayerCarIndex };

        DriversUpdate update = Parse(header, numActiveCars: 1, new ParticipantFields { YourTelemetry = yourTelemetry });

        Assert.Equal(expected, update.Drivers[0]!.IsTelemetryVisible);
    }

    [Fact]
    public void ParticipantsOfTheWrongSizeAreReportedAndSkipped()
    {
        byte[] packet = SpecPacketBuilder.BuildParticipants(new(), 1, [new()]);
        Array.Resize(ref packet, packet.Length - 1);

        SessionUpdate? update = _parser.Parse(packet, _failures.Add);

        Assert.Null(update);
        ReadFailedEventArgs failure = Assert.Single(_failures);
        Assert.Equal(ReadFailure.WrongSize, failure.Failure);
        Assert.Equal(SpecPacketBuilder.ParticipantsPacketId, failure.PacketId);
    }

    private DriversUpdate Parse(HeaderFields header, byte numActiveCars, params ParticipantFields[] participants) =>
        Assert.IsType<DriversUpdate>(_parser.Parse(SpecPacketBuilder.BuildParticipants(header with { SessionUid = SessionUid }, numActiveCars, participants), _failures.Add));
}
