using Microsoft.AspNetCore.Mvc;

using Monitor.App.Server.Controllers.DTOs;
using Monitor.Domain;

namespace Monitor.App.Server.Controllers;

[ApiController]
[Route("api")]
public class MonitorController : Controller
{
    private const string Iso8601TimestampFormat = "yyyy-MM-ddTHH:mm:ssZ";

    private readonly IInfluxRepository _influxRepository;
    private readonly IConfiguration _configuration;

    public MonitorController(IInfluxRepository influxRepository, IConfiguration configuration)
    {
        _influxRepository = influxRepository;
        _configuration = configuration;
    }

    [HttpGet("imeis")]
    public async Task<IActionResult> GetImeisAsync()
    {
        var imeis = await _influxRepository.GetImeisAsync();
        return Ok(imeis);
    }

    [HttpGet("timezone")]
    public IActionResult GetTimeZone()
    {
        var timeZone = _configuration["TZ"] ?? "UTC";
        return Ok(new { timeZone });
    }

    [HttpGet("fields")]
    public async Task<IActionResult> GetFieldsAsync([FromQuery(Name = "imei")] string imei)
    {
        var fields = await _influxRepository.GetFieldsAsync(imei);
        return Ok(fields);
    }

    [HttpGet("telemetry")]
    public async Task<IActionResult> GetTelemetryAsync([FromQuery(Name = "imei")] string imei)
    {
        var telemetry = await _influxRepository.GetTelemetriesAsync(imei);

        var series = new TelemetrySeriesDto
        {
            Speed = telemetry
                .Select(t => new TimeValueDto
                {
                    Time = FormatTime(t.Time),
                    Value = t.Speed
                })
                .ToList(),

            Fls485Levels = telemetry
                .SelectMany(t => t.Fls485Levels.Keys)
                .Distinct()
                .ToDictionary(
                    level => level,
                    level => telemetry
                        .Select(t => new TimeValueDto
                        {
                            Time = FormatTime(t.Time),
                            Value = t.Fls485Levels.GetValueOrDefault(level, 0.0)
                        })
                        .ToList()
                ),

            Fls485LevelTotal = telemetry
                .Select(t => new TimeValueDto
                {
                    Time = FormatTime(t.Time),
                    Value = t.Fls485Levels.Values.Sum()
                })
                .ToList(),

            MainPowerVoltage = telemetry
                .Select(t => new TimeValueDto
                {
                    Time = FormatTime(t.Time),
                    Value = t.MainPowerVoltage
                })
                .ToList()
        };

        var track = telemetry
            .Where(t => t.Location != null)
            .Select(t => new TrackPointDto
            {
                Time = FormatTime(t.Time),
                Lat = t.Location!.Latitude,
                Lon = t.Location!.Longitude,
                EventTime = new DateTimeOffset(t.Time).ToUnixTimeSeconds()
            })
            .ToList();

        var response = new TelemetryResponseDto
        {
            Series = series,
            Track = track
        };

        return Ok(response);
    }

    private static string FormatTime(DateTime time) => time.ToUniversalTime().ToString(Iso8601TimestampFormat);
}
