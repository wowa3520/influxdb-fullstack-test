namespace Monitor.Domain.Entities;

public class TelemetryResult
{
    public required IReadOnlyList<TelemetrySnapshot> Data { get; set; }
    
    public required string AggregationWindow { get; set; }
    
    public required string AggregationDescription { get; set; }
}
