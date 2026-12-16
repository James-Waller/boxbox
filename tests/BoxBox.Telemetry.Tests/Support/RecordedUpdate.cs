using BoxBox.Domain;

namespace BoxBox.Telemetry.Tests.Support;

internal sealed record RecordedUpdate(int PacketNumber) : SessionUpdate(SessionId: 0);
