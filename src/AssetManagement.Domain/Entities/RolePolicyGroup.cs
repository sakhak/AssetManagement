using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssetManagement.Domain.Entities
{
    [Table("ROLE_POLICY_GROUPS")]
    public class RolePolicyGroup
    {
        [Key]
        [Column("ID")]
        public int ID { get; set; }

        [Column("ROLENAME")]
        [StringLength(255)]
        public required string RoleName { get; set; }
        [Column("PlCGROUPKEY")]
        [StringLength(255)]
        public required string PlcGroupKey { get; set; }

        public override string ToString()
        {
            return $"ID: {ID}, RoleName: {RoleName}, PlcGroupKey: {PlcGroupKey}";
        }
    }
}
