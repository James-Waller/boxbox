using BoxBox.Domain.Models;

namespace BoxBox.Domain.Updates;

public sealed record SessionStartedUpdate(ulong SessionId) : SessionUpdate(SessionId)
{
    protected internal override Session ApplyTo(Session session) => Session.Start(SessionId);
}
