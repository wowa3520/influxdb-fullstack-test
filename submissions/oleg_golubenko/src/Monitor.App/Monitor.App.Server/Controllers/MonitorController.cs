using Microsoft.AspNetCore.Mvc;

using Monitor.App.Server.Controllers.DTOs;
using Monitor.Domain;

namespace Monitor.App.Server.Controllers;

[ApiController]
[Route("api")]
public class MonitorController : Controller
{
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
                .Take(10).Select(t => new TimeValueDto
                {
                    Time = t.Time.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ"),
                    Value = t.Speed
                })
                .ToList(),

            Fls485Level2 = telemetry
                .Take(10).Select(t => new TimeValueDto
                {
                    Time = t.Time.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ"),
                    Value = t.Fls485Level2
                })
                .ToList(),

            MainPowerVoltage = telemetry
                .Take(10).Select(t => new TimeValueDto
                {
                    Time = t.Time.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ"),
                    Value = t.MainPowerVoltage
                })
                .ToList()
        };

        var track = telemetry
            .Where(t => t.Location != null)
            .Take(10)
            .Select(t => new TrackPointDto
            {
                Time = t.Time.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ"),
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
}
