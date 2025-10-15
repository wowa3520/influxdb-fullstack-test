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
    public async Task<IActionResult> GetTelemetryAsync(
        [FromQuery(Name = "imei")] string imei,
        [FromQuery(Name = "start")] string? start = null,
        [FromQuery(Name = "end")] string? end = null)
    {
        DateTime? startDate = null;
        DateTime? endDate = null;

        // Parse start date if provided
        if (!string.IsNullOrWhiteSpace(start))
        {
            if (!DateTime.TryParse(start, out var parsedStart))
            {
                return BadRequest($"Invalid start date format: {start}");
            }
            startDate = parsedStart.ToUniversalTime();
        }

        // Parse end date if provided
        if (!string.IsNullOrWhiteSpace(end))
        {
            if (!DateTime.TryParse(end, out var parsedEnd))
            {
                return BadRequest($"Invalid end date format: {end}");
            }
            endDate = parsedEnd.ToUniversalTime();
        }

        // Validate date range
        if (startDate.HasValue && endDate.HasValue && startDate.Value >= endDate.Value)
        {
            return BadRequest("Start date must be earlier than end date");
        }

        var telemetryResult = await _influxRepository.GetTelemetriesAsync(imei, startDate, endDate);
        var telemetry = telemetryResult.Data;

        var series = new TelemetrySeriesDto
        {
            Speed = telemetry
                .Select(t => new TimeIntValueDto
                {
                    Time = FormatTime(t.Time),
                    Value = Convert.ToInt64(t.Speed)
                })
                .ToList(),

            Fls485Level2 = telemetry
                .Select(t => new TimeIntValueDto
                {
                    Time = FormatTime(t.Time),
                    Value = Convert.ToInt64(t.Fls485Levels.Values.Sum())
                })
                .ToList(),

            MainPowerVoltage = telemetry
                .Select(t => new TimeDoubleValueDto
                {
                    Time = FormatTime(t.Time),
                    Value = Math.Round(t.MainPowerVoltage, 2)
                })
                .ToList()
        };

        var track = telemetry
            .Where(t => t.Location != null)
            .Select(t => new TrackPointDto
            {
                Time = FormatTime(t.Time),
                EventTime = t.EventTime,
                Lat = t.Location!.Latitude,
                Lon = t.Location!.Longitude,
            })
            .ToList();

        var response = new TelemetryResponseDto
        {
            Series = series,
            Track = track,
        };

        return Ok(response);
    }

    [HttpGet("v2/telemetry")]
    public async Task<IActionResult> GetTelemetryV2Async(
        [FromQuery(Name = "imei")] string imei,
        [FromQuery(Name = "start")] string? start = null,
        [FromQuery(Name = "end")] string? end = null)
    {
        DateTime? startDate = null;
        DateTime? endDate = null;

        // Parse start date if provided
        if (!string.IsNullOrWhiteSpace(start))
        {
            if (!DateTime.TryParse(start, out var parsedStart))
            {
                return BadRequest($"Invalid start date format: {start}");
            }
            startDate = parsedStart.ToUniversalTime();
        }

        // Parse end date if provided
        if (!string.IsNullOrWhiteSpace(end))
        {
            if (!DateTime.TryParse(end, out var parsedEnd))
            {
                return BadRequest($"Invalid end date format: {end}");
            }
            endDate = parsedEnd.ToUniversalTime();
        }

        // Validate date range
        if (startDate.HasValue && endDate.HasValue && startDate.Value >= endDate.Value)
        {
            return BadRequest("Start date must be earlier than end date");
        }

        var telemetryResult = await _influxRepository.GetTelemetriesAsync(imei, startDate, endDate);
        var telemetry = telemetryResult.Data;

        var series = new TelemetryV2SeriesDto
        {
            Speed = telemetry
                .Select(t => new TimeIntValueDto
                {
                    Time = FormatTime(t.Time),
                    Value = Convert.ToInt64(t.Speed)
                })
                .ToList(),

            Fls485Levels = telemetry
                .SelectMany(t => t.Fls485Levels.Keys)
                .Distinct()
                .ToDictionary(
                    level => level,
                    level => telemetry
                        .Select(t => new TimeIntValueDto
                        {
                            Time = FormatTime(t.Time),
                            Value = Convert.ToInt64(t.Fls485Levels.GetValueOrDefault(level, 0.0))
                        })
                        .ToList()
                ),

            Fls485LevelTotal = telemetry
                .Select(t => new TimeIntValueDto
                {
                    Time = FormatTime(t.Time),
                    Value = Convert.ToInt64(t.Fls485Levels.Values.Sum())
                })
                .ToList(),

            MainPowerVoltage = telemetry
                .Select(t => new TimeDoubleValueDto
                {
                    Time = FormatTime(t.Time),
                    Value = Math.Round(t.MainPowerVoltage, 2)
                })
                .ToList()
        };

        var track = telemetry
            .Where(t => t.Location != null)
            .Select(t => new TrackPointDto
            {
                Time = FormatTime(t.Time),
                EventTime = t.EventTime,
                Lat = t.Location!.Latitude,
                Lon = t.Location!.Longitude,
            })
            .ToList();

        var response = new TelemetryV2ResponseDto
        {
            Series = series,
            Track = track,
            AggregationWindow = telemetryResult.AggregationWindow,
            AggregationDescription = telemetryResult.AggregationDescription
        };

        return Ok(response);
    }

    private static string FormatTime(DateTime time) => time.ToUniversalTime().ToString(Iso8601TimestampFormat);
}
