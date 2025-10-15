namespace Monitor.Domain.Entities;

public class TelemetrySnapshot
{
    public required string Imei { get; init; }

    public DateTime Time { get; init; }

    public required long EventTime { get; init; }

    public GeoPoint? Location { get; init; }

    public double Speed { get; init; }

    public Dictionary<int, double> Fls485Levels { get; init; } = new();

    public double MainPowerVoltage { get; init; }
}
