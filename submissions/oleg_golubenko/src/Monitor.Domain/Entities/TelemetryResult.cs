namespace Monitor.Domain.Entities;

public class TelemetryResult
{
    public required IReadOnlyList<TelemetrySnapshot> Data { get; init; }

    public required string AggregationWindow { get; init; }

    public required string AggregationDescription { get; init; }
}
