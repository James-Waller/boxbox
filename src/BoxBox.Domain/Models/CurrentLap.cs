namespace BoxBox.Domain.Models;

public sealed record CurrentLap(int Number, float? DistanceM, int? TimeMs, bool IsValid);
