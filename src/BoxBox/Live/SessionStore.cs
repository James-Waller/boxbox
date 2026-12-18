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

        Session session = (Current, update) switch
        {
            (Session current, _) => current.Apply(update),
            (null, SessionStartedUpdate started) => Session.Start(started.SessionId),
            (null, _) => throw new InvalidOperationException($"A {update.GetType().Name} arrived before any session started"),
        };

        Volatile.Write(ref _current, session);
    }
}
