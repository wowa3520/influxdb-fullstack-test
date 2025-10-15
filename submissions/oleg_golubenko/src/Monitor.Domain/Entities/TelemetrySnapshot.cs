namespace Monitor.Domain.Entities;

public class TelemetrySnapshot
{
    public required string Imei { get; set; }

    public DateTime Time { get; set; }

    public required long EventTime { get; set; }

    public GeoPoint? Location { get; set; }

    public double Speed { get; set; }

    public Dictionary<int, double> Fls485Levels { get; set; } = new();

    public double MainPowerVoltage { get; set; }
}
