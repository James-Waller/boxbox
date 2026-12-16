using System.Collections.Immutable;

namespace BoxBox.Domain;

public sealed record DriversUpdate(ulong SessionId, ImmutableArray<Driver?> Drivers) : SessionUpdate(SessionId);
