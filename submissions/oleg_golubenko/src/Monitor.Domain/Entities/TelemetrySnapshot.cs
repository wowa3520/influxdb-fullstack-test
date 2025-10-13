namespace Monitor.Domain.Entities;

public class TelemetrySnapshot
{
    public required string Imei { get; set; }

    public DateTime Time { get; set; }

    public GeoPoint? Location { get; set; }

    public double Speed { get; set; }

    public double Fls485Level2 { get; set; }

    public double MainPowerVoltage { get; set; }
}
