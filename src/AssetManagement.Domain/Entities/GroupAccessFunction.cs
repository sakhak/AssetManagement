using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssetManagement.Domain.Entities
{

    [Table("GROUP_ACCESS_FUNCTIONS")]
    public class GroupAccessFunction
    {
        [Key]
        [Column("ID")]
        public int ID { get; set; }

        [Column("FUNCTIONKEY")]
        [StringLength(255)]
        public required string FunctionKey { get; set; }
        [Column("PLCGROUPKEY")]
        [StringLength(255)]
        public required string PlcGroupKey { get; set; }

        public override string ToString()
        {
            return $"ID: {ID}, FunctionKey: {FunctionKey}, PlcGroupKey: {PlcGroupKey}";
        }
    }
}
