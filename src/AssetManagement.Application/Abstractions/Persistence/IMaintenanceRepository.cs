using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Abstractions.Persistence;

public sealed record MaintenanceRecordFilter(
    int? AssetId = null,
    string? Status = null,
    string? Type = null,
    DateTime? From = null,
    DateTime? To = null,
    string? Search = null,
    DateTime? UpdatedSince = null);

public interface IMaintenanceRepository
{
    Task<MaintenanceSchedule?> FindScheduleAsync(int id, CancellationToken ct);
    Task<MaintenanceSchedule?> FindScheduleWithAssetAsync(int id, CancellationToken ct);
    Task<List<MaintenanceSchedule>> GetSchedulesAsync(int? assetId, bool activeOnly, DateTime? updatedSince, CancellationToken ct);
    Task<List<MaintenanceSchedule>> GetActiveSchedulesWithAssetsAsync(string? department, string? location, CancellationToken ct);
    Task<bool> ActiveScheduleTitleExistsAsync(int assetId, string title, int? excludeId, CancellationToken ct);
    void Add(MaintenanceSchedule schedule);

    Task<MaintenanceRecord?> FindRecordAsync(int id, CancellationToken ct);
    Task<MaintenanceRecord?> FindRecordWithAssetAsync(int id, CancellationToken ct);
    Task<(List<MaintenanceRecord> Items, int Total)> GetRecordsPagedAsync(MaintenanceRecordFilter filter, int pageNumber, int pageSize, CancellationToken ct);
    Task<List<MaintenanceRecord>> GetRecordsForReportAsync(DateTime? from, DateTime? to, string? type, string? status, CancellationToken ct);
    Task<MaintenanceRecord?> FindOpenRecordForScheduleAsync(int scheduleId, CancellationToken ct);
    Task<bool> RecordExistsForRepairAsync(int repairRecordId, CancellationToken ct);
    void Add(MaintenanceRecord record);
}
