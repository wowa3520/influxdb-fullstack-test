using Monitor.Domain.Entities;

namespace Monitor.Domain;

public interface IInfluxRepository
{
    Task<IReadOnlyList<string>> GetImeisAsync();

    Task<IReadOnlyList<string>> GetFieldsAsync(string imei);

    Task<IReadOnlyList<TelemetrySnapshot>> GetTelemetriesAsync(string imei);

    Task<IReadOnlyList<TelemetrySnapshot>> GetTelemetriesAsync(string imei, DateTime? start, DateTime? end);
}
