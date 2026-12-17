using BoxBox.Domain.Models;

namespace BoxBox.Domain.Updates;

public abstract record SessionUpdate(ulong SessionId)
{
    protected internal abstract Session ApplyTo(Session session);
}
