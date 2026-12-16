namespace BoxBox.Domain.Models;

public sealed record Car(int CarIndex)
{
    public int? Position { get; init; }

    public PitStatus? PitStatus { get; init; }

    public ResultStatus? ResultStatus { get; init; }

    public CurrentLap? CurrentLap { get; init; }

    public Timing? Timing { get; init; }

    public Penalties? Penalties { get; init; }

    public Driver? Driver { get; init; }
}
