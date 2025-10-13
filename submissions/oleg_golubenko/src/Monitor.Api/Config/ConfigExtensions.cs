using dotenv.net;
using Monitor.Database.Config;

namespace Monitor.Api.Config;

public static class ConfigExtensions
{
    public static void AddInfluxConfig(this WebApplicationBuilder builder)
    {
        DotEnv.Load();

        var influxDict = new Dictionary<string, string?>
        {
            ["InfluxConfig:InfluxUrl"] = Environment.GetEnvironmentVariable("INFLUX_URL"),
            ["InfluxConfig:InfluxOrg"] = Environment.GetEnvironmentVariable("INFLUX_ORG"),
            ["InfluxConfig:InfluxBucket"] = Environment.GetEnvironmentVariable("INFLUX_BUCKET"),
            ["InfluxConfig:InfluxMeasurement"] = Environment.GetEnvironmentVariable("INFLUX_MEASUREMENT"),
            ["InfluxConfig:InfluxToken"] = Environment.GetEnvironmentVariable("INFLUX_TOKEN"),
            ["InfluxConfig:Tz"] = Environment.GetEnvironmentVariable("TZ")
        };

        builder.Configuration.AddInMemoryCollection(influxDict);
        
        builder.Services
            .AddOptionsWithValidateOnStart<InfluxConfig>()
            .BindConfiguration("InfluxConfig")
            .ValidateDataAnnotations();
    }
}
