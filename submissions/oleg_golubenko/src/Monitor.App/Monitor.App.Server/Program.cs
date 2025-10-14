using Monitor.App.Server.Config;
using Monitor.Database;
using Monitor.Domain;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.AddInfluxConfig();
builder.Services.AddScoped<IInfluxRepository, InfluxDbRepository>();

builder.Services.AddControllers();

var app = builder.Build();

app.UseDefaultFiles();
app.MapStaticAssets();

// Configure the HTTP request pipeline.

//app.UseHttpsRedirection();
//app.UseAuthorization();

app.MapControllers();

app.MapFallbackToFile("/index.html");

app.Run();
