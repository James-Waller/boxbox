namespace BoxBox.Domain;

public sealed record CurrentLap(int Number, float? DistanceM, int? TimeMs, bool IsValid);
