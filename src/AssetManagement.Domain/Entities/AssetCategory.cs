using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssetManagement.Domain.Entities;

[Table("ASSET_CATEGORY")]
public class AssetCategory
{
    [Key]
    [Column("ID")]
    public int Id { get; set; }

    [Column("CODE")]
    [StringLength(30)]
    public string Code { get; set; } = string.Empty;

    [Column("NAME")]
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Column("DESCRIPTION")]
    [StringLength(500)]
    public string? Description { get; set; }

    [Column("DEFAULT_PROFILE_ID")]
    public int? DefaultProfileId { get; set; }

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
