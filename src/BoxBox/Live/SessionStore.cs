using BoxBox.Domain.Changes;
using BoxBox.Domain.Models;
using BoxBox.Domain.Updates;

namespace BoxBox.Live;

internal sealed class SessionStore
{
    private Session? _current;

    public Session? Current => Volatile.Read(ref _current);

    public void Apply(SessionChange change)
    {
        Session session = change switch
        {
            SessionStart start => Session.Start(start.SessionId),
            SessionUpdate update => Current?.Apply(update) ?? throw new InvalidOperationException($"A {update.GetType().Name} arrived before any session started"),
        };

        Volatile.Write(ref _current, session);
    }
}
