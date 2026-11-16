using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using AssetManagement.Domain.Rules;

namespace AssetManagement.Domain.Entities
{
    [Table("ASSETS")]
    public class Asset
    {
        public int Id { get; set; }
        [MaxLength(9)]
        public string? Slug { get; set; }
        [Required]
        [Display(Name = "Asset Number")]
        [StringLength(150)]
        public required string AssetNumber { get; set; }

        [Required]
        [Display(Name = "Asset Name")]
        [StringLength(150)]
        public required string AssetName { get; set; }

        [Required]
        [StringLength(150)]
        public required string Department { get; set; }

        [Required]
        [StringLength(255)]
        public required string Description { get; set; }

        [Display(Name = "Purchase Date")]
        [DataType(DataType.Date)]
        public DateTime PurchaseDate { get; set; } = DateTime.Now;

        [Display(Name = "Purchase Cost")]
        [DataType(DataType.Currency)]
        public decimal PurchaseCost { get; set; }
        [StringLength(50)]
        public string Currency { get; set; } = "USD";
        [Required]
        [StringLength(150)]
        public required string Status { get; set; }

        [Required]
        [StringLength(150)]
        public required string Location { get; set; }

        [Display(Name = "Last Maintenance Date")]
        [DataType(DataType.Date)]
        public DateTime? LastMaintenanceDate { get; set; }

        [Display(Name = "Created At")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [Display(Name = "Updated At")]
        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        [Column("AssetImageId")]
        public int? AssetImageId { get; set; }

        [Column("DELETED")]
        public int? Deleted { get; set; } = 0;
        public FileStorage? File { get; set; }

        [JsonIgnore]
        public AssetMovement? AssetMovement { get; set; }

        [JsonIgnore]
        public RepairRecord? RepairRecord { get; set; }
        [JsonIgnore]
        public DisposalRecord? DisposalRecord { get; set; }

        public int? CategoryId { get; set; }
        public int? DepreciationProfileId { get; set; }
        public int? UsefulLifeMonths { get; set; }
        public decimal? SalvagePercent { get; set; }
        public DateTime? DepreciationStartDate { get; set; }
        public int? GoodsReceiptLineId { get; set; }

        public DepreciationResult CalculateDepreciation(DateTime? asOf = null) =>
            DepreciationCalculator.Calculate(
                PurchaseCost,
                SalvagePercent ?? 0,
                UsefulLifeMonths ?? DepreciationCalculator.DefaultUsefulLifeMonths,
                DepreciationStartDate ?? PurchaseDate,
                asOf ?? DateTime.Now);

        public decimal CalculateBookValue(DateTime? asOf = null) => CalculateDepreciation(asOf).BookValue;

        public void ApplyDepreciationProfile(DepreciationProfile profile, DateTime? startDate)
        {
            DepreciationProfileId = profile.Id;
            UsefulLifeMonths = profile.UsefulLifeMonths;
            SalvagePercent = profile.SalvagePercent;
            DepreciationStartDate = startDate ?? PurchaseDate;
        }
    }
}
