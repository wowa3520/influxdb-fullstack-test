using System.ComponentModel.DataAnnotations;

namespace Monitor.Database.Config;

public class InfluxConfig
{
    [Required]
    public required string Url { get; set; }

    [Required]
    public required string Org { get; set; }

    [Required]
    public required string Bucket { get; set; }

    [Required]
    public required string Measurement { get; set; }

    [Required]
    public required string Token { get; set; }
}
