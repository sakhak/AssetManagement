using AssetManagement.Application.Abstractions.Services;

namespace AssetManagement.UnitTests.Support;

public sealed class FakeDocumentNumbers : IDocumentNumberGenerator
{
    private int _po;
    private int _grn;

    public Task<string> NextPurchaseOrderNumberAsync(CancellationToken ct) =>
        Task.FromResult($"PO_{++_po}");

    public Task<string> NextGoodsReceiptNumberAsync(CancellationToken ct) =>
        Task.FromResult($"GRN_{++_grn}");
}
