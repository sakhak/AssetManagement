using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Abstractions.Persistence;

public interface IPurchaseOrderRepository
{
    Task<PurchaseOrder?> FindWithLinesAsync(int id, CancellationToken ct);
    Task<(List<PurchaseOrder> Items, int Total)> GetPagedAsync(string? search, string? status, int pageNumber, int pageSize, CancellationToken ct);
    Task<Dictionary<int, int>> GetReceivedQuantitiesAsync(int purchaseOrderId, CancellationToken ct);
    void Add(PurchaseOrder order);
}
