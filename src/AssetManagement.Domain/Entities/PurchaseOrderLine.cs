using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssetManagement.Domain.Entities;

[Table("PURCHASE_ORDER_LINE")]
public class PurchaseOrderLine
{
    [Key]
    [Column("ID")]
    public int Id { get; set; }

    [Column("PURCHASE_ORDER_ID")]
    public int PurchaseOrderId { get; set; }

    [Column("LINE_NO")]
    public int LineNo { get; set; }

    [Column("DESCRIPTION")]
    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [Column("CATEGORY_CODE")]
    [StringLength(50)]
    public string? CategoryCode { get; set; }

    [Column("DEPRECIATION_PROFILE_ID")]
    public int? DepreciationProfileId { get; set; }

    [Column("QUANTITY")]
    public int Quantity { get; set; }

    [Column("UNIT_COST")]
    public decimal UnitCost { get; set; }

    public PurchaseOrder? PurchaseOrder { get; set; }
}
