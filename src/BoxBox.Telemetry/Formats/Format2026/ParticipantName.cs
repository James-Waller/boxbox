using System.Runtime.CompilerServices;

namespace BoxBox.Telemetry.Formats.Format2026;

[InlineArray(PacketLimits.MaxParticipantNameBytes)]
internal struct ParticipantName
{
    private byte _element;
}
