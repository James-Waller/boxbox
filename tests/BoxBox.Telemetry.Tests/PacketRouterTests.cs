using BoxBox.Domain.Updates;
using BoxBox.Telemetry.Formats;
using BoxBox.Telemetry.Routing;
using BoxBox.Telemetry.Testing;
using BoxBox.Telemetry.Tests.Support;
using Xunit;

namespace BoxBox.Telemetry.Tests;

public sealed class PacketRouterTests
{
    private readonly List<ReadFailedEventArgs> _failures = [];

    [Fact]
    public void PacketReachesParserForItsFormat()
    {
        using RecordingParser format2025 = new(packetFormat: 2025);
        using RecordingParser format2026 = new(packetFormat: 2026);
        PacketRouter router = CreateRouter(format2025, format2026);
        byte[] packet = SpecPacketBuilder.BuildPacket(new() { PacketFormat = 2026, PacketId = 2 }, packetSizeBytes: 1399);

        SessionUpdate? update = router.Route(packet);

        Assert.Empty(format2025.Packets);
        Assert.Equal(packet, Assert.Single(format2026.Packets));
        Assert.Equal(new RecordedUpdate(PacketNumber: 1), update);
        Assert.Equal(CountsWith(parsed: 1), CountsOf(router));
        Assert.Empty(_failures);
    }

    [Fact]
    public void PacketInUnsupportedFormatIsCountedReportedAndSkipped()
    {
        using RecordingParser format2026 = new();
        PacketRouter router = CreateRouter(format2026);

        SessionUpdate? update = router.Route(SpecPacketBuilder.BuildHeader(new() { PacketFormat = 2025 }));

        Assert.Null(update);
        Assert.Empty(format2026.Packets);
        Assert.Equal(CountsWith(unsupportedFormat: 1), CountsOf(router));
        ReadFailedEventArgs failure = Assert.Single(_failures);
        Assert.Equal(ReadFailure.UnsupportedFormat, failure.Failure);
        Assert.Equal((ushort)2025, failure.PacketFormat);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(SpecPacketBuilder.HeaderSizeBytesFromSpecFieldTable - 1)]
    public void PacketTooShortForHeaderIsCountedReportedAndSkipped(int length)
    {
        PacketRouter router = CreateRouter(PacketFormats.CreateSupportedParsers());
        byte[] header = SpecPacketBuilder.BuildHeader(new());

        SessionUpdate? update = router.Route(header.AsSpan(0, length));

        Assert.Null(update);
        Assert.Equal(CountsWith(tooShort: 1), CountsOf(router));
        ReadFailedEventArgs failure = Assert.Single(_failures);
        Assert.Equal(ReadFailure.TooShort, failure.Failure);
        Assert.Equal(length, failure.PacketSizeBytes);
    }

    [Fact]
    public void SupportedFormatsParseFormat2026()
    {
        PacketRouter router = CreateRouter(PacketFormats.CreateSupportedParsers());

        SessionUpdate? update = router.Route(SpecPacketBuilder.BuildLapData(new() { PacketFormat = 2026 }, [new()]));

        Assert.IsType<RunningOrderUpdate>(update);
        Assert.Equal(1, router.ParsedCount);
    }

    [Fact]
    public void PacketTypeBoxBoxDoesNotReadYetIsNotCountedAsParsed()
    {
        PacketRouter router = CreateRouter(PacketFormats.CreateSupportedParsers());

        SessionUpdate? update = router.Route(SpecPacketBuilder.BuildHeader(new() { PacketFormat = 2026, PacketId = 0 }));

        Assert.Null(update);
        Assert.Equal(CountsWith(), CountsOf(router));
        Assert.Empty(_failures);
    }

    [Fact]
    public void ParserThatThrowsIsCountedAsParserErrorAndTheNextPacketStillParses()
    {
        InvalidOperationException bug = new("A parser bug");
        bool shouldThrow = true;
        StubParser parser = new(_ => shouldThrow ? throw bug : new RecordedUpdate(PacketNumber: 2));
        PacketRouter router = CreateRouter(parser);
        byte[] packet = SpecPacketBuilder.BuildHeader(new());

        SessionUpdate? failed = router.Route(packet);
        shouldThrow = false;
        SessionUpdate? parsed = router.Route(packet);

        Assert.Null(failed);
        Assert.Equal(new RecordedUpdate(PacketNumber: 2), parsed);
        Assert.Equal(CountsWith(parsed: 1, parserError: 1), CountsOf(router));
        ReadFailedEventArgs failure = Assert.Single(_failures);
        Assert.Equal(ReadFailure.ParserError, failure.Failure);
        Assert.Same(bug, failure.Error);
    }

    [Fact]
    public void WrongSizeReportedByParserLosesThePacketAndIsNotCountedAsParsed()
    {
        StubParser parser = new(report =>
        {
            report(new(ReadFailure.WrongSize));
            return null;
        });
        PacketRouter router = CreateRouter(parser);

        SessionUpdate? update = router.Route(SpecPacketBuilder.BuildHeader(new()));

        Assert.Null(update);
        Assert.Equal(CountsWith(wrongSize: 1), CountsOf(router));
        Assert.Equal(ReadFailure.WrongSize, Assert.Single(_failures).Failure);
    }

    [Fact]
    public void UnknownValueReportedByParserKeepsThePacket()
    {
        StubParser parser = new(report =>
        {
            report(new(ReadFailure.UnknownValue) { FieldName = "m_pitStatus" });
            report(new(ReadFailure.UnknownValue) { FieldName = "m_resultStatus" });
            return new RecordedUpdate(PacketNumber: 1);
        });
        PacketRouter router = CreateRouter(parser);

        SessionUpdate? update = router.Route(SpecPacketBuilder.BuildHeader(new()));

        Assert.Equal(new RecordedUpdate(PacketNumber: 1), update);
        Assert.Equal(CountsWith(parsed: 1, unknownValue: 2), CountsOf(router));
        Assert.Equal(["m_pitStatus", "m_resultStatus"], _failures.Select(failure => failure.FieldName));
    }

    [Fact]
    public void WrongSizeOnOnePacketDoesNotLoseTheNext()
    {
        int call = 0;
        StubParser parser = new(report =>
        {
            if (++call == 1)
            {
                report(new(ReadFailure.WrongSize));
                return null;
            }

            return new RecordedUpdate(PacketNumber: call);
        });
        PacketRouter router = CreateRouter(parser);
        byte[] packet = SpecPacketBuilder.BuildHeader(new());

        router.Route(packet);
        SessionUpdate? update = router.Route(packet);

        Assert.Equal(new RecordedUpdate(PacketNumber: 2), update);
        Assert.Equal(CountsWith(parsed: 1, wrongSize: 1), CountsOf(router));
    }

    [Theory]
    [MemberData(nameof(EveryReadFailure))]
    public void EachReadFailureIsCountedOnItsOwn(ReadFailure failure)
    {
        StubParser parser = new(report =>
        {
            report(new(failure));
            return null;
        });
        PacketRouter router = CreateRouter(parser);

        router.Route(SpecPacketBuilder.BuildHeader(new()));

        Assert.All(Enum.GetValues<ReadFailure>(), counted => Assert.Equal(counted == failure ? 1 : 0, router.GetFailureCount(counted)));
    }

    public static TheoryData<ReadFailure> EveryReadFailure => [.. Enum.GetValues<ReadFailure>()];

    private static TelemetryCounts CountsOf(PacketRouter router) =>
        CountsWith(
            router.ParsedCount,
            router.GetFailureCount(ReadFailure.UnsupportedFormat),
            router.GetFailureCount(ReadFailure.TooShort),
            router.GetFailureCount(ReadFailure.WrongSize),
            router.GetFailureCount(ReadFailure.UnknownValue),
            router.GetFailureCount(ReadFailure.ParserError));

    private static TelemetryCounts CountsWith(
        long parsed = 0,
        long unsupportedFormat = 0,
        long tooShort = 0,
        long wrongSize = 0,
        long unknownValue = 0,
        long parserError = 0) =>
        new(Received: 0, Dropped: 0, parsed, unsupportedFormat, tooShort, wrongSize, unknownValue, parserError, RecordingDropped: 0, RecordingFailed: 0);

    private PacketRouter CreateRouter(params IFormatParser[] parsers) => new(new ParserLookup(parsers), _failures.Add);
}
