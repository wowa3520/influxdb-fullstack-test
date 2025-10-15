using System.Collections.Immutable;

using Ardalis.GuardClauses;

using InfluxDB.Client;
using InfluxDB.Client.Core.Flux.Domain;

using Microsoft.Extensions.Options;

using Monitor.Database.Config;
using Monitor.Domain;
using Monitor.Domain.Entities;

namespace Monitor.Database;

public sealed class InfluxDbRepository : IInfluxRepository, IDisposable
{
    private const int ImeiDaysOffset = 90;
    private const string Iso8601DateTimeFormat = "yyyy-MM-ddTHH:mm:ssZ";

    private readonly InfluxDBClient _client;
    private readonly InfluxConfig _influxConfig;

    public InfluxDbRepository(IOptions<InfluxConfig> optionsAccessor)
    {
        _influxConfig = optionsAccessor.Value;
        _client = new InfluxDBClient(_influxConfig.Url, _influxConfig.Token);
    }

    async Task<IReadOnlyList<string>> IInfluxRepository.GetImeisAsync()
    {
        var flux = $"""
            from(bucket:"{_influxConfig.Bucket}") 
            |> range(start: -{ImeiDaysOffset}d)
            |> filter(fn: (r) => r._measurement == "{_influxConfig.Measurement}")
            |> keep(columns: ["imei"])
            |> group()
            |> distinct(column: "imei")
            |> sort(columns: ["imei"])
            """;

        List<FluxTable> tables = await QueryFluxAsync(flux);

        return tables
            .SelectMany(table => table.Records)
            .Select(record => record.GetValueByKey("_value")?.ToString() ?? string.Empty)
            .Where(imei => !string.IsNullOrWhiteSpace(imei))
            .ToImmutableList();
    }

    public async Task<IReadOnlyList<string>> GetFieldsAsync(string imei)
    {
        Guard.Against.NullOrWhiteSpace(imei, nameof(imei));
        imei = EscapeFluxString(imei);

        var flux = $"""
            from(bucket:"{_influxConfig.Bucket}") 
            |> range(start: -{ImeiDaysOffset}d)
            |> filter(fn: (r) => r["_measurement"] == "{_influxConfig.Measurement}")
            |> filter(fn: (r) => r["imei"] == "{imei}")
            |> keep(columns: ["_field"])
            |> group()
            |> distinct(column: "_field")
            |> sort(columns: ["_field"])
            """;

        List<FluxTable> tables = await QueryFluxAsync(flux);

        return tables
            .SelectMany(table => table.Records)
            .Select(record => record.GetValueByKey("_value")?.ToString() ?? string.Empty)
            .Where(field => !string.IsNullOrWhiteSpace(field))
            .ToImmutableList();
    }

    public async Task<TelemetryResult> GetTelemetriesAsync(
        string imei,
        DateTime? start = null,
        DateTime? end = null)
    {
        Guard.Against.NullOrWhiteSpace(imei, nameof(imei));
        imei = EscapeFluxString(imei);

        // Set default values if not provided
        var startTime = start ?? DateTime.UtcNow.AddDays(-1);
        var endTime = end ?? DateTime.UtcNow;

        // Ensure times are in UTC
        if (startTime.Kind != DateTimeKind.Utc)
        {
            startTime = DateTime.SpecifyKind(startTime, DateTimeKind.Utc);
        }
        if (endTime.Kind != DateTimeKind.Utc)
        {
            endTime = DateTime.SpecifyKind(endTime, DateTimeKind.Utc);
        }

        var startTimeStr = startTime.ToString(Iso8601DateTimeFormat);
        var endTimeStr = endTime.ToString(Iso8601DateTimeFormat);

        // Calculate duration and get appropriate aggregation window
        var duration = endTime - startTime;
        var aggregationWindow = GetAggregationWindow(duration);
        var aggregationDescription = GetAggregationDescription(aggregationWindow);

        var flux = $$"""
            start = time(v: "{{startTimeStr}}")
            stop  = time(v: "{{endTimeStr}}")

            from(bucket:"{{_influxConfig.Bucket}}") 
            |> range(start: start, stop: stop)
            |> filter(fn: (r) => r["_measurement"] == "{{_influxConfig.Measurement}}" and r["imei"] == "{{imei}}")
            |> filter(fn: (r) => r["_field"] == "speed" or r["_field"] == "fls485_level_1" or r["_field"] == "fls485_level_2" or r["_field"] == "fls485_level_3" or r["_field"] == "fls485_level_4" or r["_field"] == "latitude" or r["_field"] == "longitude" or r["_field"] == "main_power_voltage" or r["_field"] == "event_time")
            |> aggregateWindow(every: {{aggregationWindow}}, fn: mean, createEmpty: false)
            |> pivot(rowKey: ["_time"], columnKey: ["_field"], valueColumn: "_value")
            |> sort(columns: ["_time"])
            |> map(fn: (r) => ({
                r with
                main_power_voltage: if exists r.main_power_voltage then float(v: r.main_power_voltage) / 1000.0 else float(v: 0.0),
                event_time: if exists r.event_time then int(v: r.event_time) else int(v: 0)
            }))
            """;

        List<FluxTable> tables = await QueryFluxAsync(flux);

        var telemetryData = tables.SelectMany(table => table.Records)
            .Select(record =>
            {
                DateTime time = (record.GetTimeInDateTime() ?? DateTime.MinValue).ToUniversalTime();
                long eventTime = ConvertToUnixSeconds(record.GetValueByKey("event_time"));

                if (eventTime == default)
                {
                    eventTime = new DateTimeOffset(time).ToUnixTimeSeconds();
                }

                return new TelemetrySnapshot
                {
                    Imei = imei,
                    Time = time,
                    EventTime = eventTime,
                    Speed = record.GetValueByKey("speed") as double? ?? 0.0,
                    Fls485Levels = new Dictionary<int, double>
                    {
                        [1] = record.GetValueByKey("fls485_level_1") as double? ?? 0.0,
                        [2] = record.GetValueByKey("fls485_level_2") as double? ?? 0.0,
                        [3] = record.GetValueByKey("fls485_level_3") as double? ?? 0.0,
                        [4] = record.GetValueByKey("fls485_level_4") as double? ?? 0.0
                    },
                    Location = new GeoPoint
                    {
                        Latitude = record.GetValueByKey("latitude") as double? ?? 0.0,
                        Longitude = record.GetValueByKey("longitude") as double? ?? 0.0,
                    },
                    MainPowerVoltage = record.GetValueByKey("main_power_voltage") as double? ?? 0.0,
                };
            })
            .Where(telemetry => telemetry.Time != DateTime.MinValue && HasValidCoordinates(telemetry.Location))
            .ToImmutableList();

        return new TelemetryResult
        {
            Data = telemetryData,
            AggregationWindow = aggregationWindow,
            AggregationDescription = aggregationDescription
        };
    }

    private static long ConvertToUnixSeconds(object? eventTime)
    {
        if (eventTime is null)
        {
            return default;
        }

        // If it's already a long/int, return as is (assuming it's already UNIX seconds)
        if (eventTime is long longValue)
        {
            return longValue;
        }

        if (eventTime is int intValue)
        {
            return intValue;
        }

        // If it's a string, try to parse it as integer
        if (eventTime is string stringValue)
        {
            if (long.TryParse(stringValue, out var parsedValue))
            {
                return parsedValue;
            }
        }

        // If it's a double, convert to long
        if (eventTime is double doubleValue)
        {
            return (long)doubleValue;
        }

        return default;
    }

    private Task<List<FluxTable>> QueryFluxAsync(string flux) =>
        _client.GetQueryApi().QueryAsync(flux, _influxConfig.Org);

    private string EscapeFluxString(string value) =>
        value.Replace("\\", "\\\\").Replace("\"", "\\\"");

    private string GetAggregationWindow(TimeSpan duration) => duration.TotalHours switch
    {
        <= 6 => "1m",
        <= 24 => "5m",
        <= 168 => "30m",
        <= 672 => "2h",
        <= 4320 => "12h",
        _ => "1d"
    };

    private string GetAggregationDescription(string window) => window switch
    {
        "1m" => "1 минута (детальные данные)",
        "5m" => "5 минут (средние значения)",
        "30m" => "30 минут (средние значения)",
        "2h" => "2 часа (средние значения)",
        "12h" => "12 часов (средние значения)",
        "1d" => "1 день (средние значения)",
        _ => $"Интервал: {window}"
    };

    private static bool HasValidCoordinates(GeoPoint? location)
    {
        if (location is null)
        {
            return false;
        }

        // Filter out invalid coordinates (0,0) and null/default values
        return location.Latitude != 0.0 && location.Longitude != 0.0 &&
               Math.Abs(location.Latitude) <= 90.0 && Math.Abs(location.Longitude) <= 180.0;
    }

    public void Dispose()
    {
        _client.Dispose();
        GC.SuppressFinalize(this);
    }
}
