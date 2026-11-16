using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssetManagement.Domain.Entities;
[Table("CATEGORY_ROLE")]
public class EmpCategoryRole
{
    [Key]
    [Column("ID")]
    public int Id { get; set; }

    [Column("EMP_CATEGORY")]
    [StringLength(255)]
    public string? EmpCategory { get; set; }

    [Column("ROLE_NAME")]
    [StringLength(255)]
    public string? RoleName { get; set; }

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
