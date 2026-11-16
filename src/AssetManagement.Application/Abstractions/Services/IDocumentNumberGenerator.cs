namespace AssetManagement.Application.Abstractions.Services;

public interface IDocumentNumberGenerator
{
    Task<string> NextPurchaseOrderNumberAsync(CancellationToken ct);
    Task<string> NextGoodsReceiptNumberAsync(CancellationToken ct);
}
