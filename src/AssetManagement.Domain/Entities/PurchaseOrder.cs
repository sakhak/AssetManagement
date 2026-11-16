using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using AssetManagement.Domain.Constants;

namespace AssetManagement.Domain.Entities;

[Table("PURCHASE_ORDER")]
public class PurchaseOrder
{
    [Key]
    [Column("ID")]
    public int Id { get; set; }

    [Column("PO_NUMBER")]
    [StringLength(50)]
    public string PoNumber { get; set; } = string.Empty;

    [Column("SUPPLIER_ID")]
    public Guid? SupplierId { get; set; }

    [Column("VENDOR_NAME")]
    [StringLength(250)]
    public string VendorName { get; set; } = string.Empty;

    [Column("ORDER_DATE")]
    public DateTime OrderDate { get; set; } = DateTime.Now;

    [Column("CURRENCY")]
    [StringLength(10)]
    public string Currency { get; set; } = "USD";

    [Column("STATUS")]
    [StringLength(30)]
    public string Status { get; set; } = PurchaseOrderStatus.Draft;

    [Column("REMARKS")]
    [StringLength(1000)]
    public string? Remarks { get; set; }

    [Column("APPROVED_BY")]
    [StringLength(100)]
    public string? ApprovedBy { get; set; }

    [Column("APPROVED_AT")]
    public DateTime? ApprovedAt { get; set; }

    [Column("CREATED_AT")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [Column("CREATED_BY")]
    [StringLength(100)]
    public string? CreatedBy { get; set; }

    [Column("UPDATED_AT")]
    public DateTime? UpdatedAt { get; set; }

    [Column("UPDATED_BY")]
    [StringLength(100)]
    public string? UpdatedBy { get; set; }

    public List<PurchaseOrderLine> Lines { get; set; } = [];

    [NotMapped]
    public decimal TotalAmount => Lines.Sum(l => l.Quantity * l.UnitCost);

    [NotMapped]
    public bool CanBeEdited => Status == PurchaseOrderStatus.Draft;

    [NotMapped]
    public bool CanReceive => Status is PurchaseOrderStatus.Approved or PurchaseOrderStatus.PartiallyReceived;

    public void Approve(string? approvedBy)
    {
        Status = PurchaseOrderStatus.Approved;
        ApprovedBy = approvedBy;
        ApprovedAt = DateTime.Now;
    }

    public void Cancel(string? updatedBy)
    {
        Status = PurchaseOrderStatus.Cancelled;
        UpdatedAt = DateTime.Now;
        UpdatedBy = updatedBy;
    }

    public void RefreshReceiptStatus(IReadOnlyDictionary<int, int> receivedByLine)
    {
        var received = Lines.Sum(l => receivedByLine.GetValueOrDefault(l.Id));
        var ordered = Lines.Sum(l => l.Quantity);

        Status = received <= 0
            ? PurchaseOrderStatus.Approved
            : received >= ordered ? PurchaseOrderStatus.Received : PurchaseOrderStatus.PartiallyReceived;
    }
}
