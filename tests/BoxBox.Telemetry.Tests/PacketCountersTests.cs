using BoxBox.Telemetry.Counting;
using Xunit;

namespace BoxBox.Telemetry.Tests;

public sealed class PacketCountersTests
{
    public static TheoryData<ReadFailure> EveryReadFailure => [.. Enum.GetValues<ReadFailure>()];

    [Theory]
    [MemberData(nameof(EveryReadFailure))]
    public void EveryReadFailureIncrementsExactlyOneCount(ReadFailure failure)
    {
        PacketCounters counters = new();

        counters.IncrementFailureCount(failure);

        Assert.Equal(1, SumFailureCounts(counters.TakeSnapshot()));
    }

    [Fact]
    public void EachReadFailureHasItsOwnCount()
    {
        PacketCounters counters = new();

        foreach (ReadFailure failure in Enum.GetValues<ReadFailure>())
        {
            counters.IncrementFailureCount(failure);
        }

        Assert.Equal(
            new TelemetryCounts(Received: 0, Dropped: 0, Parsed: 0, UnsupportedFormat: 1, TooShort: 1, WrongSize: 1, UnknownValue: 1, ParserError: 1, RecordingDropped: 0, RecordingFailed: 0),
            counters.TakeSnapshot());
    }

    private static long SumFailureCounts(TelemetryCounts counts) =>
        counts.UnsupportedFormat + counts.TooShort + counts.WrongSize + counts.UnknownValue + counts.ParserError;
}
