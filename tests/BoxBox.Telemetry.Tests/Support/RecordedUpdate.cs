using BoxBox.Domain.Models;
using BoxBox.Domain.Updates;

namespace BoxBox.Telemetry.Tests.Support;

internal sealed record RecordedUpdate(int PacketNumber) : SessionUpdate(SessionId: 0)
{
    protected override Session ApplyTo(Session session) => session;
}
