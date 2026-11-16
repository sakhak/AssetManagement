using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Persistence.Repositories;

internal sealed class GoodsReceiptRepository(AppDbContext db) : IGoodsReceiptRepository
{
    public Task<GoodsReceipt?> FindWithLinesAsync(int id, CancellationToken ct) =>
        db.GoodsReceipts
            .Include(r => r.PurchaseOrder)
            .Include(r => r.Lines).ThenInclude(l => l.PurchaseOrderLine)
            .FirstOrDefaultAsync(r => r.Id == id, ct);

    public Task<GoodsReceiptLine?> FindLineAsync(int lineId, CancellationToken ct) =>
        db.GoodsReceiptLines
            .Include(l => l.PurchaseOrderLine)
            .Include(l => l.GoodsReceipt).ThenInclude(r => r!.PurchaseOrder)
            .FirstOrDefaultAsync(l => l.Id == lineId, ct);

    public async Task<(List<GoodsReceipt> Items, int Total)> GetPagedAsync(
        string? search, int? purchaseOrderId, int pageNumber, int pageSize, CancellationToken ct)
    {
        IQueryable<GoodsReceipt> query = db.GoodsReceipts.AsNoTracking();

        if (purchaseOrderId.HasValue) query = query.Where(r => r.PurchaseOrderId == purchaseOrderId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.ToLower();
            query = query.Where(r => r.GrnNumber.ToLower().Contains(term) || r.PurchaseOrder!.PoNumber.ToLower().Contains(term));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .Include(r => r.PurchaseOrder)
            .Include(r => r.Lines).ThenInclude(l => l.PurchaseOrderLine)
            .OrderByDescending(r => r.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task<Dictionary<int, int>> GetTaggedCountsAsync(IReadOnlyCollection<int> lineIds, CancellationToken ct)
    {
        if (lineIds.Count == 0) return [];

        var ids = lineIds.Select(i => (int?)i).ToList();
        var rows = await db.Assets
            .Where(a => a.Deleted == 0 && ids.Contains(a.GoodsReceiptLineId))
            .Select(a => a.GoodsReceiptLineId)
            .ToListAsync(ct);

        return rows.Where(r => r.HasValue).GroupBy(r => r!.Value).ToDictionary(g => g.Key, g => g.Count());
    }

    public void Add(GoodsReceipt receipt) => db.GoodsReceipts.Add(receipt);
}
