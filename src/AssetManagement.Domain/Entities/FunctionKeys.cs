using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssetManagement.Domain.Entities
{
    [Table("FUNCTION_KEYS")]
    public class FunctionKeys
    {
        [Key]
        [Column("ID")]
        public int ID { get; set; }

        [Column("NAME")]
        [StringLength(255)]
        public required string Name { get; set; }
        [Column("FUNCTIONKEY")]
        [StringLength(255)]
        public required string FunctionKey { get; set; }

        public override string ToString()
        {
            return $"ID: {ID}, Name: {Name}, FunctionKey: {FunctionKey}";
        }
    }
}
