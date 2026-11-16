namespace AssetManagement.Application.Contracts.Responses;

public class AssetResponse
{
    public int Id { get; set; }
    public string? Slug { get; set; }
    public string AssetNumber { get; set; } = string.Empty;
    public string AssetName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime PurchaseDate { get; set; }
    public decimal PurchaseCost { get; set; }
    public string Currency { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public DateTime? LastMaintenanceDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int? AssetImageId { get; set; }
    public int? CategoryId { get; set; }
    public int? Deleted { get; set; }
    public int? DepreciationProfileId { get; set; }
    public int? UsefulLifeMonths { get; set; }
    public decimal? SalvagePercent { get; set; }
    public DateTime? DepreciationStartDate { get; set; }
    public int? GoodsReceiptLineId { get; set; }
}
