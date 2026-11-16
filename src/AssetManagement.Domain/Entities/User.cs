using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssetManagement.Domain.Entities;

[Table("LOGIN_USER")]
public class User
{
    [Key][Column("ID")] public int Id { get; set; }

    [Column("STAFF_ID")]
    [StringLength(100)]
    public string? StaffId { get; set; }

    [Column("BR_CODE")]
    [StringLength(100)]
    public string? BranchCode { get; set; }

    [Column("BR_NAME")]
    [StringLength(255)]
    public string? BranchName { get; set; }

    [Column("COURTESY")]
    [StringLength(100)]
    public string? Courtesy { get; set; }

    [Column("FIRSTNAME")]
    [StringLength(255)]
    public string? FirstName { get; set; }

    [Column("LASTNAME")]
    [StringLength(255)]
    public string? LastName { get; set; }

    [Column("KHMER_NAME")]
    [StringLength(250)]
    public string? KhmerName { get; set; }

    [Column("GENDER")][StringLength(100)] public string? Gender { get; set; }

    [Column("POST_TITLE")]
    [StringLength(500)]
    public string? PostTitle { get; set; }

    [Column("DEPARTMENT")]
    [StringLength(500)]
    public string? Department { get; set; }

    [Column("DISPLAY_NAME")]
    [StringLength(255)]
    public string? DisplayName { get; set; }

    [Column("USERNAME")]
    [StringLength(255)]
    public string? Username { get; set; }

    [Column("PASSWORD")] public string? Password { get; set; }

    [Column("MAIL")][StringLength(255)] public string? Mail { get; set; }

    [Column("MOBILE")][StringLength(150)] public string? Mobile { get; set; }

    [Column("MATERIAL_STATUS")]
    [StringLength(150)]
    public string? MaterialStatus { get; set; }

    [Column("DATE_JOIN")]
    [StringLength(255)]
    public string? DateJoin { get; set; }

    [Column("CREATED_DATE", TypeName = "DATE")]
    public DateTime? Createdate { get; set; } = DateTime.Now;

    [Column("UPDATED_DATE", TypeName = "DATE")]
    public DateTime? Updatedate { get; set; } = DateTime.Now;

    [Column("ACTIVE")]
    [StringLength(255)]
    public string? Active { get; set; } = "Y";

    [Column("SPECIAL_USER")]
    [StringLength(255)]
    public string? SpecialUser { get; set; }

    [Column("DATE_RESIGNED")]
    [StringLength(255)]
    public DateTime? DateResigned { get; set; }

    [Column("EMP_CATEGORY")]
    [StringLength(255)]
    public string? EmpCategory { get; set; }

    [Column("REMARK")]
    [StringLength(255)]
    public string? Remark { get; set; }

    [Column("LAST_LOGIN")]
    public DateTime? LastLogin { get; set; }

    [Column("EMAIL_SENT")]
    [StringLength(255)]
    public string? EmailSent { get; set; }

    [Column("CRD_MAIL_SENT")]
    [StringLength(255)]
    public string? CrdMailSent { get; set; }

    public override string ToString()
    {
        return $"Id:{Id}  StaffId: {StaffId}, BranchCode: {BranchCode}, BranchName: {BranchName}, Courtesy: {Courtesy}, FirstName: {FirstName}, LastName: {LastName}, Active:{Active}"; ;
    }

    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}

