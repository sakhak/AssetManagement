using AssetManagement.Application.Contracts.Onboarding;
using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Features.Onboarding;

internal static class OnboardingDtoFactory
{
    public static PurchaseOrderDto ToDto(PurchaseOrder order, IReadOnlyDictionary<int, int>? received = null, bool includeLines = true) => new()
    {
        Id = order.Id,
        PoNumber = order.PoNumber,
        SupplierId = order.SupplierId,
        VendorName = order.VendorName,
        OrderDate = order.OrderDate,
        Currency = order.Currency,
        Status = order.Status,
        Remarks = order.Remarks,
        ApprovedBy = order.ApprovedBy,
        ApprovedAt = order.ApprovedAt,
        TotalAmount = order.TotalAmount,
        LineCount = order.Lines.Count,
        Lines = includeLines
            ? order.Lines.OrderBy(l => l.LineNo).Select(l => new PurchaseOrderLineDto
            {
                Id = l.Id,
                LineNo = l.LineNo,
                Description = l.Description,
                CategoryCode = l.CategoryCode,
                DepreciationProfileId = l.DepreciationProfileId,
                Quantity = l.Quantity,
                UnitCost = l.UnitCost,
                LineTotal = l.Quantity * l.UnitCost,
                ReceivedQuantity = received?.GetValueOrDefault(l.Id) ?? 0
            }).ToList()
            : []
    };

    public static GoodsReceiptDto ToDto(GoodsReceipt receipt, IReadOnlyDictionary<int, int> tagged) => new()
    {
        Id = receipt.Id,
        GrnNumber = receipt.GrnNumber,
        PurchaseOrderId = receipt.PurchaseOrderId,
        PoNumber = receipt.PurchaseOrder?.PoNumber ?? string.Empty,
        Currency = receipt.PurchaseOrder?.Currency ?? string.Empty,
        ReceivedDate = receipt.ReceivedDate,
        ReceivedBy = receipt.ReceivedBy,
        Remarks = receipt.Remarks,
        Lines = receipt.Lines.Select(l => new GoodsReceiptLineDto
        {
            Id = l.Id,
            PurchaseOrderLineId = l.PurchaseOrderLineId,
            Description = l.PurchaseOrderLine?.Description ?? string.Empty,
            UnitCost = l.PurchaseOrderLine?.UnitCost ?? 0,
            DepreciationProfileId = l.PurchaseOrderLine?.DepreciationProfileId,
            QuantityReceived = l.QuantityReceived,
            TaggedQuantity = tagged.GetValueOrDefault(l.Id),
            RemainingToTag = l.QuantityReceived - tagged.GetValueOrDefault(l.Id)
        }).ToList()
    };
}
