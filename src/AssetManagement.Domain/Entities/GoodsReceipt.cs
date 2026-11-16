using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssetManagement.Domain.Entities;

[Table("GOODS_RECEIPT")]
public class GoodsReceipt
{
    [Key]
    [Column("ID")]
    public int Id { get; set; }

    [Column("GRN_NUMBER")]
    [StringLength(50)]
    public string GrnNumber { get; set; } = string.Empty;

    [Column("PURCHASE_ORDER_ID")]
    public int PurchaseOrderId { get; set; }

    [Column("RECEIVED_DATE")]
    public DateTime ReceivedDate { get; set; } = DateTime.Now;

    [Column("RECEIVED_BY")]
    [StringLength(100)]
    public string? ReceivedBy { get; set; }

    [Column("REMARKS")]
    [StringLength(1000)]
    public string? Remarks { get; set; }

    [Column("CREATED_AT")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [Column("CREATED_BY")]
    [StringLength(100)]
    public string? CreatedBy { get; set; }

    public PurchaseOrder? PurchaseOrder { get; set; }

    public List<GoodsReceiptLine> Lines { get; set; } = [];
}
