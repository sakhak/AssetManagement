using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Contracts;
using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Persistence.Repositories;

internal sealed class DisposalRecordRepository(AppDbContext db) : IDisposalRecordRepository
{
    public async Task<(List<DisposalRecord> Items, int Total)> GetPagedAsync(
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

    public async Task<DisposalTypeCountsViewModel> CountsAsync(string? searchBy, string? search, CancellationToken ct)
    {
        var query = BuildFilteredQuery(searchBy, search);

        return new DisposalTypeCountsViewModel
        {
            TotalDisposalPending = await query.Where(x => x.ApprovedBy != null && x.ApprovalDate == null).CountAsync(ct),
            TotalDisposal = await query.Where(x => x.ApprovedBy != null && x.ApprovalDate != null).CountAsync(ct)
        };
    }

    public async Task<DisposalRecord?> FindAsync(int id, CancellationToken ct) =>
        await db.DisposalRecords.FindAsync([id], ct);

    public Task<DisposalRecord?> GetSingleByMovementAndAssetAsync(int movementId, int assetId, CancellationToken ct) =>
        db.DisposalRecords.Where(x => x.AssetMovementId == movementId && x.AssetId == assetId).FirstOrDefaultAsync(ct);

    public Task<DisposalRecord?> GetByMovementAsync(int movementId, CancellationToken ct) =>
        db.DisposalRecords.FirstOrDefaultAsync(d => d.AssetMovementId == movementId, ct);

    public Task<DisposalRecord?> GetFirstByAssetAsync(int assetId, CancellationToken ct) =>
        db.DisposalRecords.FirstOrDefaultAsync(a => a.AssetId == assetId, ct);

    public Task<List<DisposalRecord>> GetForReportAsync(DateTime? from, DateTime? to, string? status, CancellationToken ct)
    {
        IQueryable<DisposalRecord> query = db.DisposalRecords.AsNoTracking().Include(d => d.Asset).Where(d => d.Deleted == 0);

        if (from is { } f) query = query.Where(d => (d.DisposalDate ?? d.ApprovalDate) >= f);
        if (to is { } t) query = query.Where(d => (d.DisposalDate ?? d.ApprovalDate) < t.Date.AddDays(1));
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(d => d.Status == status);

        return query.OrderBy(d => d.Id).ToListAsync(ct);
    }

    public void Add(DisposalRecord record) => db.DisposalRecords.Add(record);

    private IQueryable<DisposalRecord> BuildFilteredQuery(string? searchBy, string? search)
    {
        IQueryable<DisposalRecord> query = db.DisposalRecords.Include(m => m.Asset).Where(a => a.Deleted == 0);

        if (string.IsNullOrEmpty(searchBy) || string.IsNullOrEmpty(search)) return query;

        var term = search.ToLower();
        return searchBy switch
        {
            "AssetId" => query.Where(a => a.AssetId.ToString() == term),
            "AssetMovementId" => query.Where(a => a.AssetMovementId.ToString() == term),
            "DisposalMethod" => query.Where(a => (a.DisposalMethod != null ? a.DisposalMethod.ToLower() : a.DisposalMethod) == term),
            "ReasonForDisposal" => query.Where(a => (a.ReasonForDisposal != null ? a.ReasonForDisposal.ToLower() : a.ReasonForDisposal) == term),
            "BookValue" => query.Where(a => a.BookValue.ToString() == term),
            "DisposalValue" => query.Where(a => a.DisposalValue.ToString() == term),
            "DisposedTo" => query.Where(a => (a.DisposedTo != null ? a.DisposedTo.ToLower() : a.DisposedTo) == term),
            "DisposalDate" => query.Where(a => (a.DisposalDate != null ? a.DisposalDate.ToString()!.ToLower() : null) == term),
            "ApprovedBy" => query.Where(a => (a.ApprovedBy != null ? a.ApprovedBy.ToLower() : a.ApprovedBy) == term),
            "ApprovalDate" => query.Where(a => (a.ApprovalDate != null ? a.ApprovalDate.ToString()!.ToLower() : null) == term),
            _ => query
        };
    }
}
