using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssetManagement.Domain.Entities;
[Table("BRANCH")]
public partial class Branch
{
    [Key]
    [Column("ID")]
    public int Id { get; set; }
    [Column("BR_CODE")]
    [StringLength(255)]
    public string? BrCode { get; set; }
    [Column("COMPANY_ID")]
    [StringLength(255)]
    public string? CompanyId { get; set; }
    [Column("BR_SHORT_NAME")]
    [StringLength(255)]
    public string? BrShortName { get; set; }
    [Column("BR_NAME")]
    [StringLength(255)]
    public string? BrName { get; set; }
    [Column("BR_REGION")]
    [StringLength(255)]
    public string? BrRegion { get; set; }
    [Column("BR_ACC_NUMBER")]
    [StringLength(255)]
    public string? BrAccNumber { get; set; }
    [Column("CREATED_BY")]
    [StringLength(255)]
    public string? CreatedBy { get; set; }
    [Column("CREATED_DATE")]
    public DateTime? CreatedDate { get; set; }
    [Column("UPDATED_BY")]
    [StringLength(255)]
    public string? UpdatedBy { get; set; }
    [Column("UPDATED_DATE")]
    public DateTime? UpdatedDate { get; set; }
}
