using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using BoxBox.Domain.Models;
using BoxBox.Domain.Updates;
using BoxBox.Telemetry.Routing;

namespace BoxBox.Telemetry.Formats.Format2026;

internal sealed class ParticipantsParser : IPacketParser
{
    public PacketId PacketId => PacketId.Participants;

    public int SizeBytes => PacketParticipantsData.SizeBytes;

    public SessionUpdate Parse(ReadOnlySpan<byte> packet, ReportReadFailure report)
    {
        PacketParticipantsData participants = PacketParticipantsData.Read(packet);
        ReadOnlySpan<ParticipantData> cars = participants.Participants;
        int activeCarCount = CountActiveCars(participants.NumActiveCars, cars.Length, report);
        ImmutableArray<Driver?>.Builder drivers = ImmutableArray.CreateBuilder<Driver?>(cars.Length);

        for (int carIndex = 0; carIndex < cars.Length; carIndex++)
        {
            drivers.Add(carIndex < activeCarCount ? ToDriver(cars[carIndex], carIndex, participants.Header) : null);
        }

        return new DriversUpdate(participants.Header.SessionUid, drivers.MoveToImmutable());
    }

    private static int CountActiveCars(byte numActiveCars, int slotCount, ReportReadFailure report)
    {
        if (numActiveCars <= slotCount)
        {
            return numActiveCars;
        }

        report(new(ReadFailure.UnknownValue)
        {
            PacketId = (byte)PacketId.Participants,
            FieldName = "m_numActiveCars",
            FieldValue = numActiveCars.ToString(CultureInfo.InvariantCulture),
        });

        return slotCount;
    }

    private static Driver ToDriver(in ParticipantData participant, int carIndex, in PacketHeader header) =>
        new(
            Name: DecodeName(participant.Name),
            TeamName: TeamNames.TryFind(participant.TeamId),
            LiveryColour: ToLiveryColour(participant),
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

    private static RgbColour? ToLiveryColour(in ParticipantData participant)
    {
        if (participant.NumColours == 0)
        {
            return null;
        }

        LiveryColour first = participant.LiveryColours[0];
        return new RgbColour(first.Red, first.Green, first.Blue);
    }
}
