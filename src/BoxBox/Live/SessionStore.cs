using BoxBox.Domain.Models;
using BoxBox.Domain.Updates;

namespace BoxBox.Live;

internal sealed class SessionStore
{
    private Session? _current;

    public Session? Current => Volatile.Read(ref _current);

    public void Apply(SessionUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);

        Session? current = Current;
        Session session = current is not null && current.SessionId == update.SessionId
            ? current
            : Session.Start(update.SessionId);

        Volatile.Write(ref _current, session.Apply(update));
    }
}
