using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssetManagement.Domain.Entities;
[Table("POSITION_ROLE")]
public class StaffRole
{
    [Key]
    [Column("ID")]
    public int Id { get; set; }

    [Column("ROLE_NAME")]
    [StringLength(255)]
    public string? RoleName { get; set; }

    [Column("STAFF_POSITION")]
    [StringLength(255)]
    public string? StaffPosition { get; set; }
    [Column("STATUS")]
    [StringLength(255)]
    public string? Status { get; set; }

    [Column("CREATED_DATE")]
    public DateTime? CreatedDate { get; set; }

    [Column("UPDATED_DATE")]
    public DateTime? UpdatedDate { get; set; }

    [Column("CREATED_BY")]
    [StringLength(255)]
    public string? CreatedBy { get; set; }

    [Column("UPDATED_BY")]
    [StringLength(255)]
    public string? UpdatedBy { get; set; }
}