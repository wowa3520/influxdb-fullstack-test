using System.Text.Json.Serialization;

namespace Monitor.App.Server.Controllers.DTOs;

public class TelemetrySeriesDto
{
    [JsonPropertyName("speed")]
    public required List<TimeIntValueDto> Speed { get; set; }

    [JsonPropertyName("fls485_levels")]
    public required Dictionary<int, List<TimeIntValueDto>> Fls485Levels { get; set; }

    [JsonPropertyName("fls485_level_total")]
    public required List<TimeIntValueDto> Fls485LevelTotal { get; set; }

    [JsonPropertyName("main_power_voltage")]
    public required List<TimeValueDto> MainPowerVoltage { get; set; }
}

public class TimeIntValueDto
{
    [JsonPropertyName("time")]
    public required string Time { get; set; }

    [JsonPropertyName("value")]
    public required long Value { get; set; }
}

public class TimeValueDto
{
    [JsonPropertyName("time")]
    public required string Time { get; set; }

    [JsonPropertyName("value")]
    public required double Value { get; set; }
}

public class TrackPointDto
{
    [JsonPropertyName("time")]
    public required string Time { get; set; }

    [JsonPropertyName("lat")]
    public required double Lat { get; set; }

    [JsonPropertyName("lon")]
    public required double Lon { get; set; }

    [JsonPropertyName("event_time")]
    public required long EventTime { get; set; }
}

public class TelemetryResponseDto
{
    [JsonPropertyName("series")]
    public required TelemetrySeriesDto Series { get; set; }

    [JsonPropertyName("track")]
    public required List<TrackPointDto> Track { get; set; }

    [JsonPropertyName("aggregation_window")]
    public required string AggregationWindow { get; set; }

    [JsonPropertyName("aggregation_description")]
    public required string AggregationDescription { get; set; }
}
