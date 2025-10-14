using Monitor.Database.Config;

namespace Monitor.App.Server.Config;

public static class ConfigExtensions
{
    public static void AddInfluxConfig(this WebApplicationBuilder builder)
    {
        builder.Services
            .AddOptionsWithValidateOnStart<InfluxConfig>()
            .BindConfiguration("Influx")
            .ValidateDataAnnotations();
    }
}
