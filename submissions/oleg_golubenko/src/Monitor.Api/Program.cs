using Microsoft.Extensions.Options;
using Monitor.Api.Config;
using Monitor.Database;
using Monitor.Database.Config;
using Monitor.Domain;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Load environment variables from .env file
builder.AddInfluxConfig();

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddScoped<IInfluxRepository, InfluxDbRepository>();

var app = builder.Build();

app.MapDefaultEndpoints();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

var options = app.Services.GetRequiredService<IOptions<InfluxConfig>>();

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
