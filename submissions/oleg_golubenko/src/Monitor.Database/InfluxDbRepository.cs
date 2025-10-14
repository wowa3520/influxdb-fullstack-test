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
            |> range(start: -1h)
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
            |> range(start: -30d)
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

    public async Task<IReadOnlyList<TelemetrySnapshot>> GetTelemetriesAsync(string imei)
    {
        // Default to last 24 hours for backward compatibility
        var end = DateTime.UtcNow;
        var start = end.AddDays(-1);
        return await GetTelemetriesAsync(imei, start, end);
    }

    public async Task<IReadOnlyList<TelemetrySnapshot>> GetTelemetriesAsync(string imei, DateTime? start, DateTime? end)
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

        var startTimeStr = startTime.ToString("yyyy-MM-ddTHH:mm:ssZ");
        var endTimeStr = endTime.ToString("yyyy-MM-ddTHH:mm:ssZ");

        var flux = $$"""
            start = time(v: "{{startTimeStr}}")
            stop  = time(v: "{{endTimeStr}}")

            from(bucket:"{{_influxConfig.Bucket}}") 
            |> range(start: start, stop: stop)
            |> filter(fn: (r) => r["_measurement"] == "{{_influxConfig.Measurement}}" and r["imei"] == "{{imei}}")
            |> filter(fn: (r) => r["_field"] == "speed" or r["_field"] == "fls485_level_1" or r["_field"] == "fls485_level_2" or r["_field"] == "fls485_level_3" or r["_field"] == "fls485_level_4" or r["_field"] == "latitude" or r["_field"] == "longitude" or r["_field"] == "main_power_voltage" or r["_field"] == "event_time")
            |> aggregateWindow(every: 10m, fn: mean, createEmpty: false)
            |> pivot(rowKey: ["_time"], columnKey: ["_field"], valueColumn: "_value")
            |> sort(columns: ["_time"])
            |> map(fn: (r) => ({
                r with
                main_power_voltage: if exists r.main_power_voltage then float(v: r.main_power_voltage) / 1000.0 else  float(v: 0.0)
            }))
            """;

        List<FluxTable> tables = await QueryFluxAsync(flux);

        return tables.SelectMany(table => table.Records)
            .Select(record => new TelemetrySnapshot
            {
                Imei = imei,
                Time = record.GetTimeInDateTime() ?? DateTime.MinValue,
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
                    EventUnixTime = record.GetValueByKey("event_time") as long? ?? 0L,
                },
                MainPowerVoltage = record.GetValueByKey("main_power_voltage") as double? ?? 0.0,
            })
            .Where(telemetry => telemetry.Time != DateTime.MinValue)
            .ToImmutableList();
    }

    private async Task<List<FluxTable>> QueryFluxAsync(string flux)
    {
        QueryApi queryApi = _client.GetQueryApi();
        var tables = await queryApi.QueryAsync(flux, _influxConfig.Org);
        return tables;
    }

    private string EscapeFluxString(string value) =>
        value.Replace("\\", "\\\\").Replace("\"", "\\\"");

    public void Dispose()
    {
        _client.Dispose();
        GC.SuppressFinalize(this);
    }
}
