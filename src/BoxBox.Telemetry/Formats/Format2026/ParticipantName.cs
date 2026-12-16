using System.Runtime.CompilerServices;

namespace BoxBox.Telemetry.Formats.Format2026;

[InlineArray(ArrayLengths.ParticipantNameBytes)]
internal struct ParticipantName
{
    private byte _element;
}
