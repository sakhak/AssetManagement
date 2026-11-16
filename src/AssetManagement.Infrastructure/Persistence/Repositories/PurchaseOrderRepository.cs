using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Persistence.Repositories;

internal sealed class PurchaseOrderRepository(AppDbContext db) : IPurchaseOrderRepository
{
    public Task<PurchaseOrder?> FindWithLinesAsync(int id, CancellationToken ct) =>
        db.PurchaseOrders.Include(o => o.Lines).FirstOrDefaultAsync(o => o.Id == id, ct);

    public async Task<(List<PurchaseOrder> Items, int Total)> GetPagedAsync(
        string? search, string? status, int pageNumber, int pageSize, CancellationToken ct)
    {
        IQueryable<PurchaseOrder> query = db.PurchaseOrders.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(o => o.Status == status);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.ToLower();
            query = query.Where(o => o.PoNumber.ToLower().Contains(term) || o.VendorName.ToLower().Contains(term));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .Include(o => o.Lines)
            .OrderByDescending(o => o.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task<Dictionary<int, int>> GetReceivedQuantitiesAsync(int purchaseOrderId, CancellationToken ct)
    {
        var rows = await db.GoodsReceiptLines
            .Where(l => l.GoodsReceipt!.PurchaseOrderId == purchaseOrderId)
            .Select(l => new { l.PurchaseOrderLineId, l.QuantityReceived })
            .ToListAsync(ct);

        return rows.GroupBy(r => r.PurchaseOrderLineId).ToDictionary(g => g.Key, g => g.Sum(x => x.QuantityReceived));
    }

    public void Add(PurchaseOrder order) => db.PurchaseOrders.Add(order);
}
