namespace Monitor.Domain.Entities;

public class GeoPoint
{
    public double Latitude { get; init; }

    public double Longitude { get; init; }

    public long EventUnixTime { get; init; }
}
