using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssetManagement.Domain.Entities
{
    [Table("POLICY_GROUPS")]
    public class PolicyGroup
    {
        [Key]
        [Column("GROUPID")]
        public int GroupId { get; set; }

        [Column("PLCGROUPNAME")]
        [StringLength(255)]
        public required string PlcGroupName { get; set; }
        [Column("PLCGROUPKEY")]
        [StringLength(255)]
        public required string PlcGroupKey { get; set; }

        public override string ToString()
        {
            return $"GroupId: {GroupId}, PlcGroupName: {PlcGroupName}, PlcGroupKey: {PlcGroupKey}";
        }
    }
}
