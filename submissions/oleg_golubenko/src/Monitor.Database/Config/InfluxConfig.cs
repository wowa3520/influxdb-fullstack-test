using System.ComponentModel.DataAnnotations;

namespace Monitor.Database.Config;

public class InfluxConfig
{
    [Required]
    public required string InfluxUrl { get; set; }

    [Required]
    public required string InfluxOrg { get; set; }

    [Required]
    public required string InfluxBucket { get; set; }

    [Required]
    public required string InfluxMeasurement { get; set; }

    [Required]
    public required string InfluxToken { get; set; }

    [Required]
    public required string Tz { get; set; }
}
