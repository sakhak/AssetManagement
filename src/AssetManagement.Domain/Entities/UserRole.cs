using System.ComponentModel.DataAnnotations.Schema;
using System.Data;

namespace AssetManagement.Domain.Entities;
[Table("USER_ROLE")]
public class UserRole
{
    [Column("USER_ID")]
    public int UserId { get; set; }
    [Column("ROLE_ID")]
    public int RoleId { get; set; }

    public Role? Role { get; set; }
    public User? User { get; set; }

    public override string ToString()
    {
        return $"UserId: {UserId}, RoleId: {RoleId}";
    }
}