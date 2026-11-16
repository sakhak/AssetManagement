using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssetManagement.Domain.Entities
{
    [Table("PROXY_DELEGATION")]
    public class ProxyDelegation
    {
        [Key]
        [Column("ID")]
        public int Id { get; set; }
        [Column("ORIGINAL_STAFFID")]
        public string? OriginalStaffId { get; set; }
        [Column("PROXY_STAFFID")]
        public string? ProxyStaffId { get; set; }
        [Column("DELEGATED_ROLE")]
        public string? DelegatedRole { get; set; }
        [Column("START_DATE")]
        public DateTime? StartDate { get; set; }
        [Column("END_DATE")]
        public DateTime? EndDate { get; set; }
        [Column("REMARK")]
        [StringLength(255)]
        public string? Remark { get; set; }
        [Column("STATUS")]
        public string? Status { get; set; }
        [Column("BRCODE")]
        [StringLength(255)]
        public string? Brcode { get; set; }
        [Column("CREATED_DATE")]
        public DateTime? CreatedDate { get; set; }
        [Column("CREATED_BY")]
        public string? CreatedBy { get; set; }
        [Column("UPDATED_DATE")]
        public DateTime? UpdatedDate { get; set; }
        [Column("UPDATED_BY")]
        public string? UpdatedBy { get; set; }
    }
}
