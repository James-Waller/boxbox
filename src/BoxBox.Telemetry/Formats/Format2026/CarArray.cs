using System.Runtime.CompilerServices;

namespace BoxBox.Telemetry.Formats.Format2026;

[InlineArray(ArrayLengths.Cars)]
internal struct CarArray<T>
    where T : unmanaged
{
    private T _element;
}
