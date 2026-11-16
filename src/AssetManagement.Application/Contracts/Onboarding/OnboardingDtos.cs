namespace AssetManagement.Application.Contracts.Onboarding;

public class PurchaseOrderLineDto
{
    public int Id { get; set; }
    public int LineNo { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? CategoryCode { get; set; }
    public int? DepreciationProfileId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public decimal LineTotal { get; set; }
    public int ReceivedQuantity { get; set; }
}

public class PurchaseOrderDto
{
    public int Id { get; set; }
    public string PoNumber { get; set; } = string.Empty;
    public Guid? SupplierId { get; set; }
    public string VendorName { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public string Currency { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Remarks { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public decimal TotalAmount { get; set; }
    public int LineCount { get; set; }
    public List<PurchaseOrderLineDto> Lines { get; set; } = [];
}

public class GoodsReceiptLineDto
{
    public int Id { get; set; }
    public int PurchaseOrderLineId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal UnitCost { get; set; }
    public int? DepreciationProfileId { get; set; }
    public int QuantityReceived { get; set; }
    public int TaggedQuantity { get; set; }
    public int RemainingToTag { get; set; }
}

public class GoodsReceiptDto
{
    public int Id { get; set; }
    public string GrnNumber { get; set; } = string.Empty;
    public int PurchaseOrderId { get; set; }
    public string PoNumber { get; set; } = string.Empty;
    public string Currency { get; set; } = string.Empty;
    public DateTime ReceivedDate { get; set; }
    public string? ReceivedBy { get; set; }
    public string? Remarks { get; set; }
    public List<GoodsReceiptLineDto> Lines { get; set; } = [];
}
