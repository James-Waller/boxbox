using BoxBox.Domain.Updates;
using BoxBox.Live;
using BoxBox.Telemetry;
using BoxBox.Tests.Support;
using Microsoft.Extensions.Logging;
using Xunit;

namespace BoxBox.Tests;

public sealed class FailureLogTests : IDisposable
{
    private readonly RecordingLoggerProvider _logs = new();

    private readonly FailureLog _failureLog;

    public FailureLogTests() => _failureLog = new FailureLog(_logs.CreateLogger<FailureLog>());

    [Fact]
    public void FirstFailureOfAKindIsAWarningAndRepeatsAreDebug()
    {
        _failureLog.LogReadFailure(new(ReadFailure.WrongSize) { PacketId = 2, PacketSizeBytes = 1398 }, sessionId: 1);
        _failureLog.LogReadFailure(new(ReadFailure.WrongSize) { PacketId = 2, PacketSizeBytes = 1398 }, sessionId: 1);
        _failureLog.LogReadFailure(new(ReadFailure.WrongSize) { PacketId = 2, PacketSizeBytes = 1398 }, sessionId: 1);

        Assert.Equal([LogLevel.Warning, LogLevel.Debug, LogLevel.Debug], Levels());
    }

    [Fact]
    public void EachKindHasItsOwnFirstWarning()
    {
        _failureLog.LogReadFailure(new(ReadFailure.TooShort), sessionId: 1);
        _failureLog.LogReadFailure(new(ReadFailure.UnsupportedFormat) { PacketFormat = 2025 }, sessionId: 1);
        _failureLog.LogReadFailure(new(ReadFailure.WrongSize), sessionId: 1);
        _failureLog.LogReadFailure(new(ReadFailure.UnknownValue) { FieldName = "m_pitStatus" }, sessionId: 1);
        _failureLog.LogReadFailure(new(ReadFailure.ParserError) { Error = new InvalidOperationException() }, sessionId: 1);
        _failureLog.LogApplyFailure(new DriversUpdate(1, []), new InvalidOperationException(), sessionId: 1);

        Assert.All(Levels(), level => Assert.Equal(LogLevel.Warning, level));
    }

    [Fact]
    public void EachPacketTypeHasItsOwnFirstWarning()
    {
        _failureLog.LogReadFailure(new(ReadFailure.WrongSize) { PacketId = 2 }, sessionId: 1);
        _failureLog.LogReadFailure(new(ReadFailure.WrongSize) { PacketId = 4 }, sessionId: 1);
        _failureLog.LogReadFailure(new(ReadFailure.WrongSize) { PacketId = 2 }, sessionId: 1);
        _failureLog.LogReadFailure(new(ReadFailure.WrongSize) { PacketId = 4 }, sessionId: 1);

        Assert.Equal([LogLevel.Warning, LogLevel.Warning, LogLevel.Debug, LogLevel.Debug], Levels());
    }

    [Fact]
    public void EachUnknownFieldHasItsOwnFirstWarning()
    {
        _failureLog.LogReadFailure(UnknownValue("m_pitStatus", "9"), sessionId: 1);
        _failureLog.LogReadFailure(UnknownValue("m_resultStatus", "8"), sessionId: 1);
        _failureLog.LogReadFailure(UnknownValue("m_pitStatus", "10"), sessionId: 1);

        Assert.Equal([LogLevel.Warning, LogLevel.Warning, LogLevel.Debug], Levels());
    }

    [Fact]
    public void UnknownValueLogNamesTheFieldAndValue()
    {
        _failureLog.LogReadFailure(UnknownValue("m_pitStatus", "9"), sessionId: 1);

        string message = Assert.Single(_logs.Entries).Message;
        Assert.Contains("m_pitStatus", message, StringComparison.Ordinal);
        Assert.Contains("9", message, StringComparison.Ordinal);
        Assert.Contains("car 3", message, StringComparison.Ordinal);
    }

    [Fact]
    public void NewSessionStartsWithAWarningAgain()
    {
        _failureLog.LogReadFailure(new(ReadFailure.WrongSize), sessionId: 1);
        _failureLog.LogReadFailure(new(ReadFailure.WrongSize), sessionId: 1);
        _failureLog.LogReadFailure(new(ReadFailure.WrongSize), sessionId: 2);

        Assert.Equal([LogLevel.Warning, LogLevel.Debug, LogLevel.Warning], Levels());
    }

    [Fact]
    public void FailuresBeforeAnySessionAreWarnedOnceUntilASessionStarts()
    {
        _failureLog.LogReadFailure(new(ReadFailure.UnsupportedFormat) { PacketFormat = 2025 }, sessionId: null);
        _failureLog.LogReadFailure(new(ReadFailure.UnsupportedFormat) { PacketFormat = 2025 }, sessionId: null);
        _failureLog.LogReadFailure(new(ReadFailure.UnsupportedFormat) { PacketFormat = 2025 }, sessionId: 1);

        Assert.Equal([LogLevel.Warning, LogLevel.Debug, LogLevel.Warning], Levels());
    }

    public static TheoryData<ReadFailure> EveryReadFailure => [.. Enum.GetValues<ReadFailure>(), (ReadFailure)int.MaxValue];

    [Theory]
    [MemberData(nameof(EveryReadFailure))]
    public void EveryReadFailureIsLoggedWithoutThrowing(ReadFailure failure)
    {
        _failureLog.LogReadFailure(new(failure) { Error = new InvalidOperationException() }, sessionId: 1);

        Assert.Equal(LogLevel.Warning, Assert.Single(_logs.Entries).Level);
    }

    [Fact]
    public void ApplyFailuresAreTheirOwnKind()
    {
        InvalidOperationException error = new("Apply failed");

        _failureLog.LogReadFailure(new(ReadFailure.ParserError) { Error = error }, sessionId: 1);
        _failureLog.LogApplyFailure(new DriversUpdate(1, []), error, sessionId: 1);
        _failureLog.LogApplyFailure(new DriversUpdate(1, []), error, sessionId: 1);

        Assert.Equal([LogLevel.Warning, LogLevel.Warning, LogLevel.Debug], Levels());
        Assert.Same(error, _logs.Entries[1].Exception);
        Assert.Contains(nameof(DriversUpdate), _logs.Entries[1].Message, StringComparison.Ordinal);
    }

    public void Dispose() => _logs.Dispose();

    private static ReadFailedEventArgs UnknownValue(string fieldName, string fieldValue) =>
        new(ReadFailure.UnknownValue) { PacketFormat = 2026, PacketId = 2, CarIndex = 3, FieldName = fieldName, FieldValue = fieldValue };

    private LogLevel[] Levels() => [.. _logs.Entries.Select(entry => entry.Level)];
}
