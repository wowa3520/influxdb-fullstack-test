using Monitor.Domain.Entities;

namespace Monitor.Domain;

public interface IInfluxRepository
{
    Task<IReadOnlyList<string>> GetImeisAsync();

    Task<IReadOnlyList<string>> GetFieldsAsync(string imei);

    Task<TelemetryResult> GetTelemetriesAsync(string imei, DateTime? start = null, DateTime? end = null);
}
