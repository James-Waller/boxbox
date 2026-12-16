using System.Collections.Immutable;

namespace BoxBox.Domain;

public sealed record RunningOrderUpdate(ulong SessionId, ImmutableArray<RunningOrderEntry?> Entries) : SessionUpdate(SessionId);
