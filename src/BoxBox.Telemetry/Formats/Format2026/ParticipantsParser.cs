using System.Collections.Immutable;
using System.Text;
using BoxBox.Domain.Models;
using BoxBox.Domain.Updates;
using BoxBox.Telemetry.Routing;

namespace BoxBox.Telemetry.Formats.Format2026;

internal sealed class ParticipantsParser : PacketParser<PacketParticipantsData>
{
    public override PacketId PacketId => PacketId.Participants;

    protected override SessionUpdate Parse(in PacketParticipantsData packet, ReportReadFailure report)
    {
        ReadOnlySpan<ParticipantData> cars = packet.Participants;
        int activeCarCount = CountActiveCars(packet.NumActiveCars, cars.Length, report);
        ImmutableArray<Driver?>.Builder drivers = ImmutableArray.CreateBuilder<Driver?>(cars.Length);

        for (int carIndex = 0; carIndex < cars.Length; carIndex++)
        {
            drivers.Add(carIndex < activeCarCount ? ToDriver(cars[carIndex], carIndex, packet.Header) : null);
        }

        return new DriversUpdate(packet.Header.SessionUid, drivers.MoveToImmutable());
    }

    private int CountActiveCars(byte numActiveCars, int slotCount, ReportReadFailure report)
    {
        if (numActiveCars <= slotCount)
        {
            return numActiveCars;
        }

        ReportUnknownValue("m_numActiveCars", numActiveCars, carIndex: null, report);
        return slotCount;
    }

    private static Driver ToDriver(in ParticipantData participant, int carIndex, in PacketHeader header) =>
        new(
            Name: DecodeName(participant.Name),
            TeamName: TeamNames.TryFind(participant.TeamId),
            LiveryColours: ToLiveryColours(participant),
            RaceNumber: participant.RaceNumber == 0 ? null : participant.RaceNumber,
            IsAiControlled: participant.AiControlled != 0,
            IsTelemetryVisible: participant.YourTelemetry != 0
                || carIndex == header.PlayerCarIndex
                || carIndex == header.SecondaryPlayerCarIndex);

    private static string? DecodeName(ReadOnlySpan<byte> name)
    {
        int terminator = name.IndexOf((byte)0);
        ReadOnlySpan<byte> text = terminator < 0 ? name : name[..terminator];

        return text.IsEmpty ? null : Encoding.UTF8.GetString(text);
    }

    private static ImmutableArray<RgbColour> ToLiveryColours(in ParticipantData participant)
    {
        ReadOnlySpan<LiveryColour> colours = participant.LiveryColours;
        int count = Math.Min(participant.NumColours, colours.Length);
        ImmutableArray<RgbColour>.Builder liveryColours = ImmutableArray.CreateBuilder<RgbColour>(count);

        foreach (LiveryColour colour in colours[..count])
        {
            liveryColours.Add(new RgbColour(colour.Red, colour.Green, colour.Blue));
        }

        return liveryColours.MoveToImmutable();
    }
}
