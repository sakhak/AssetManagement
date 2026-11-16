using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Abstractions.Persistence;

public interface IGoodsReceiptRepository
{
    Task<GoodsReceipt?> FindWithLinesAsync(int id, CancellationToken ct);
    Task<GoodsReceiptLine?> FindLineAsync(int lineId, CancellationToken ct);
    Task<(List<GoodsReceipt> Items, int Total)> GetPagedAsync(string? search, int? purchaseOrderId, int pageNumber, int pageSize, CancellationToken ct);
    Task<Dictionary<int, int>> GetTaggedCountsAsync(IReadOnlyCollection<int> lineIds, CancellationToken ct);
    void Add(GoodsReceipt receipt);
}
