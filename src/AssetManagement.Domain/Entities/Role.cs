using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssetManagement.Domain.Entities;
[Table("ROLE")]
public class Role
{
    [Key]
    [Column("ID")]
    public int Id { get; set; }

    [Column("NAME")]
    [StringLength(255)]
    public required string Name { get; set; }
    [Column("REMARK")]
    [StringLength(255)]
    public required string Remark { get; set; }

    public override string ToString()
    {
        return $"ID: {Id}, Name: {Name}, Remark: {Remark}";
    }

    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}
