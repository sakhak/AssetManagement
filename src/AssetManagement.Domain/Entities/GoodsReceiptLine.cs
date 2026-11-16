using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssetManagement.Domain.Entities;

[Table("GOODS_RECEIPT_LINE")]
public class GoodsReceiptLine
{
    [Key]
    [Column("ID")]
    public int Id { get; set; }

    [Column("GOODS_RECEIPT_ID")]
    public int GoodsReceiptId { get; set; }

    [Column("PURCHASE_ORDER_LINE_ID")]
    public int PurchaseOrderLineId { get; set; }

    [Column("QUANTITY_RECEIVED")]
    public int QuantityReceived { get; set; }

    public GoodsReceipt? GoodsReceipt { get; set; }

    public PurchaseOrderLine? PurchaseOrderLine { get; set; }
}
