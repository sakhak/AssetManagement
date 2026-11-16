using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssetManagement.Domain.Entities
{
    [Table("REPAIR_RECORDS")]
    public class RepairRecord
    {
        public int Id { get; set; }

        // [Required]
        public int AssetId { get; set; }

        // [ForeignKey("AssetId")]
        public Asset? Asset { get; set; }

        //[Required]
        public int AssetMovementId { get; set; }

        //[ForeignKey("AssetMovementId")]
        public AssetMovement? AssetMovement { get; set; }

        // [Required]
        [Display(Name = "Service Provider")]
        public string? ServiceProvider { get; set; }

        // [Required]
        [Display(Name = "Issue Description")]
        public string? IssueDescription { get; set; }

        [Display(Name = "Repair Status")]
        public string? RepairStatus { get; set; } = "In Queue"; // In Queue, In Progress, Completed, Unrepairable

        [Display(Name = "Diagnosis")]
        public string? Diagnosis { get; set; }

        [Display(Name = "Repair Cost")]
        [DataType(DataType.Currency)]
        public decimal? RepairCost { get; set; }

        [Display(Name = "Start Date")]
        public DateTime? StartDate { get; set; }

        [Display(Name = "Completion Date")]
        public DateTime? CompletionDate { get; set; }

        [Display(Name = "Technician")]
        public string? Technician { get; set; }

        [Display(Name = "Notes")]
        public string? Notes { get; set; }
        [Display(Name = "Created By")]
        [Column("CREATED_BY")]
        public string? CreatedBy { get; set; }
        [Display(Name = "Updated By")]
        [Column("UPDATED_BY")]
        public string? UpdatedBy { get; set; }
        [Display(Name = "Updated Date")]
        [Column("UPDATED_AT")]
        public DateTime? UpdatedAt { get; set; } = null;
    }
}
