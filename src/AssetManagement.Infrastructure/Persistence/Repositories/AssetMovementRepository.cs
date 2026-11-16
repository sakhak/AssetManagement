using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Contracts;
using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Persistence.Repositories;

internal sealed class AssetMovementRepository(AppDbContext db) : IAssetMovementRepository
{
    public async Task<(List<AssetMovement> Items, int Total)> GetPagedAsync(
        string? searchBy, string? search, int pageNumber, int pageSize, CancellationToken ct)
    {
        var query = BuildFilteredQuery(searchBy, search);
        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(a => a.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task<MovementTypeCountsViewModel> CountByTypeAsync(string? searchBy, string? search, CancellationToken ct)
    {
        var query = BuildFilteredQuery(searchBy, search);

        return new MovementTypeCountsViewModel
        {
            TotalTransfer = await query.Where(x => x.MovementType == MovementType.Transfer).CountAsync(ct),
            TotalRepair = await query.Where(x => x.MovementType == MovementType.Repair).CountAsync(ct),
            TotalDisposal = await query.Where(x => x.MovementType == MovementType.Disposal).CountAsync(ct)
        };
    }

    public async Task<AssetMovement?> FindAsync(int id, CancellationToken ct) =>
        await db.AssetMovements.FindAsync([id], ct);

    public Task<AssetMovement?> GetWithAssetAsync(int id, CancellationToken ct) =>
        db.AssetMovements.Include(m => m.Asset).FirstOrDefaultAsync(m => m.Id == id, ct);

    public Task<List<AssetMovement>> GetPendingForAssetAsync(int assetId, CancellationToken ct) =>
        db.AssetMovements
            .Where(a => a.AssetId == assetId && (a.Status == MovementStatus.Pending || a.Status == MovementStatus.PendingApproval))
            .ToListAsync(ct);

    public Task<AssetMovement?> GetDispatchedByTrackingCodeAsync(string trackingCode, CancellationToken ct) =>
        db.AssetMovements.Include(m => m.Asset)
            .FirstOrDefaultAsync(m => m.TrackingCode == trackingCode && m.Status == MovementStatus.Dispatched, ct);

    public async Task<List<MovementCount>> GetTypeStatusCountsAsync(CancellationToken ct)
    {
        var rows = await db.AssetMovements
            .Where(m => m.Deleted == 0)
            .GroupBy(m => new { m.MovementType, m.Status })
            .Select(g => new { g.Key.MovementType, g.Key.Status, Count = g.Count() })
            .ToListAsync(ct);

        return rows.Select(r => new MovementCount(r.MovementType, r.Status, r.Count)).ToList();
    }

    public Task<List<AssetMovement>> GetRecentAsync(int take, CancellationToken ct) =>
        db.AssetMovements.AsNoTracking().Include(m => m.Asset)
            .Where(m => m.Deleted == 0)
            .OrderByDescending(m => m.Id)
            .Take(take)
            .ToListAsync(ct);

    public Task<List<AssetMovement>> GetForReportAsync(DateTime? from, DateTime? to, string? type, string? status, CancellationToken ct)
    {
        IQueryable<AssetMovement> query = db.AssetMovements.AsNoTracking().Include(m => m.Asset).Where(m => m.Deleted == 0);

        if (from is { } f) query = query.Where(m => m.RequestDate >= f);
        if (to is { } t) query = query.Where(m => m.RequestDate < t.Date.AddDays(1));
        if (!string.IsNullOrWhiteSpace(type)) query = query.Where(m => m.MovementType == type);
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(m => m.Status == status);

        return query.OrderBy(m => m.RequestDate).ThenBy(m => m.Id).ToListAsync(ct);
    }

    public void Add(AssetMovement movement) => db.AssetMovements.Add(movement);

    private IQueryable<AssetMovement> BuildFilteredQuery(string? searchBy, string? search)
    {
        IQueryable<AssetMovement> query = db.AssetMovements.Include(m => m.Asset).Where(a => a.Deleted == 0);

        if (string.IsNullOrEmpty(searchBy) || string.IsNullOrEmpty(search)) return query;

        var term = search.ToLower();
        return searchBy switch
        {
            "AssetId" => query.Where(a => a.AssetId.ToString() == term),
            "MovementType" => query.Where(a => (a.MovementType != null ? a.MovementType.ToLower() : a.MovementType) == term),
            "SourceLocation" => query.Where(a => (a.SourceLocation != null ? a.SourceLocation.ToLower() : a.SourceLocation) == term),
            "CurrentCustodian" => query.Where(a => (a.CurrentCustodian != null ? a.CurrentCustodian.ToLower() : a.CurrentCustodian) == term),
            "Status" => query.Where(a => (a.Status != null ? a.Status.ToLower() : a.Status) == term),
            "DestinationLocation" => query.Where(a => (a.DestinationLocation != null ? a.DestinationLocation.ToLower() : a.DestinationLocation) == term),
            "TrackingCode" => query.Where(a => (a.TrackingCode != null ? a.TrackingCode.ToLower() : a.TrackingCode) == term),
            "NewCustodian" => query.Where(a => (a.NewCustodian != null ? a.NewCustodian.ToLower() : a.NewCustodian) == term),
            _ => query
        };
    }
}
