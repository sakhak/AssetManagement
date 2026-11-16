using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssetManagement.Domain.Entities;

[Table("DEPRECIATION_PROFILE")]
public class DepreciationProfile
{
    [Key]
    [Column("ID")]
    public int Id { get; set; }

    [Column("CODE")]
    [StringLength(50)]
    public string Code { get; set; } = string.Empty;

    [Column("NAME")]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Column("METHOD")]
    [StringLength(30)]
    public string Method { get; set; } = Constants.DepreciationMethod.StraightLine;

    [Column("USEFUL_LIFE_MONTHS")]
    public int UsefulLifeMonths { get; set; }

    [Column("SALVAGE_PERCENT")]
    public decimal SalvagePercent { get; set; }

    [Column("STATUS")]
    [StringLength(20)]
    public string Status { get; set; } = Constants.StatusCode.Active;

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
}
