using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Persistence.Repositories;

internal sealed class MaintenanceRepository(AppDbContext db) : IMaintenanceRepository
{
    public async Task<MaintenanceSchedule?> FindScheduleAsync(int id, CancellationToken ct) =>
        await db.MaintenanceSchedules.FindAsync([id], ct);

    public Task<MaintenanceSchedule?> FindScheduleWithAssetAsync(int id, CancellationToken ct) =>
        db.MaintenanceSchedules.Include(s => s.Asset).FirstOrDefaultAsync(s => s.Id == id, ct);

    public Task<List<MaintenanceSchedule>> GetSchedulesAsync(int? assetId, bool activeOnly, DateTime? updatedSince, CancellationToken ct)
    {
        IQueryable<MaintenanceSchedule> query = db.MaintenanceSchedules.AsNoTracking().Include(s => s.Asset);

        if (assetId.HasValue) query = query.Where(s => s.AssetId == assetId);
        if (activeOnly) query = query.Where(s => s.Status == StatusCode.Active);
        if (updatedSince is { } since) query = query.Where(s => (s.UpdatedAt ?? s.CreatedAt) > since);

        return query.OrderBy(s => s.NextDueDate).ThenBy(s => s.Id).ToListAsync(ct);
    }

    public Task<List<MaintenanceSchedule>> GetActiveSchedulesWithAssetsAsync(string? department, string? location, CancellationToken ct)
    {
        IQueryable<MaintenanceSchedule> query = db.MaintenanceSchedules.AsNoTracking().Include(s => s.Asset)
            .Where(s => s.Status == StatusCode.Active
                        && s.Asset != null
                        && s.Asset.Deleted == 0
                        && s.Asset.Status != AssetStatus.Disposed
                        && s.Asset.Status != AssetStatus.Retired
                        && s.Asset.Status != AssetStatus.Lost);

        if (!string.IsNullOrWhiteSpace(department)) query = query.Where(s => s.Asset!.Department == department);
        if (!string.IsNullOrWhiteSpace(location)) query = query.Where(s => s.Asset!.Location == location);

        return query.OrderBy(s => s.NextDueDate).ThenBy(s => s.Id).ToListAsync(ct);
    }

    public async Task<bool> ActiveScheduleTitleExistsAsync(int assetId, string title, int? excludeId, CancellationToken ct)
    {
        var normalized = title.Trim().ToLower();
        return await db.MaintenanceSchedules.CountAsync(s =>
            s.AssetId == assetId
            && s.Status == StatusCode.Active
            && s.Title.ToLower() == normalized
            && (excludeId == null || s.Id != excludeId), ct) > 0;
    }

    public void Add(MaintenanceSchedule schedule) => db.MaintenanceSchedules.Add(schedule);

    public async Task<MaintenanceRecord?> FindRecordAsync(int id, CancellationToken ct) =>
        await db.MaintenanceRecords.FindAsync([id], ct);

    public Task<MaintenanceRecord?> FindRecordWithAssetAsync(int id, CancellationToken ct) =>
        db.MaintenanceRecords.Include(r => r.Asset).FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<(List<MaintenanceRecord> Items, int Total)> GetRecordsPagedAsync(
        MaintenanceRecordFilter filter, int pageNumber, int pageSize, CancellationToken ct)
    {
        IQueryable<MaintenanceRecord> query = db.MaintenanceRecords.AsNoTracking().Include(r => r.Asset);

        if (filter.AssetId.HasValue) query = query.Where(r => r.AssetId == filter.AssetId);
        if (!string.IsNullOrWhiteSpace(filter.Status)) query = query.Where(r => r.Status == filter.Status);
        if (!string.IsNullOrWhiteSpace(filter.Type)) query = query.Where(r => r.Type == filter.Type);
        if (filter.From is { } from) query = query.Where(r => (r.PerformedDate ?? r.PlannedDate) >= from);
        if (filter.To is { } to) query = query.Where(r => (r.PerformedDate ?? r.PlannedDate) < to.Date.AddDays(1));
        if (filter.UpdatedSince is { } since) query = query.Where(r => (r.UpdatedAt ?? r.CreatedAt) > since);
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLower();
            query = query.Where(r =>
                r.Title.ToLower().Contains(term) ||
                (r.Asset != null && (r.Asset.AssetNumber.ToLower().Contains(term) || r.Asset.AssetName.ToLower().Contains(term))) ||
                (r.VendorName != null && r.VendorName.ToLower().Contains(term)));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(r => r.PerformedDate ?? r.PlannedDate)
            .ThenByDescending(r => r.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public Task<List<MaintenanceRecord>> GetRecordsForReportAsync(DateTime? from, DateTime? to, string? type, string? status, CancellationToken ct)
    {
        IQueryable<MaintenanceRecord> query = db.MaintenanceRecords.AsNoTracking().Include(r => r.Asset);

        if (from is { } f) query = query.Where(r => (r.PerformedDate ?? r.PlannedDate) >= f);
        if (to is { } t) query = query.Where(r => (r.PerformedDate ?? r.PlannedDate) < t.Date.AddDays(1));
        if (!string.IsNullOrWhiteSpace(type)) query = query.Where(r => r.Type == type);
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(r => r.Status == status);

        return query.OrderBy(r => r.PerformedDate ?? r.PlannedDate).ThenBy(r => r.Id).ToListAsync(ct);
    }

    public Task<MaintenanceRecord?> FindOpenRecordForScheduleAsync(int scheduleId, CancellationToken ct) =>
        db.MaintenanceRecords.Include(r => r.Asset).FirstOrDefaultAsync(r =>
            r.ScheduleId == scheduleId
            && (r.Status == MaintenanceStatus.Planned || r.Status == MaintenanceStatus.InProgress), ct);

    public async Task<bool> RecordExistsForRepairAsync(int repairRecordId, CancellationToken ct) =>
        await db.MaintenanceRecords.CountAsync(r => r.RepairRecordId == repairRecordId, ct) > 0;

    public void Add(MaintenanceRecord record) => db.MaintenanceRecords.Add(record);
}
