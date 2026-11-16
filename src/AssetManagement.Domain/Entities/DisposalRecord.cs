using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssetManagement.Domain.Entities
{
    [Table("DISPOSAL_RECORDS")]
    public class DisposalRecord
    {
        public int Id { get; set; }

        [Required]
        public int AssetId { get; set; }

        [ForeignKey("AssetId")]
        public Asset? Asset { get; set; }

        [Required]
        public int AssetMovementId { get; set; }

        [ForeignKey("AssetMovementId")]
        public AssetMovement? AssetMovement { get; set; }

        // [Required]
        [Display(Name = "Disposal Method")]
        public string? DisposalMethod { get; set; } // Sale, Recycle, Donation, Scrap

        // [Required]
        [Display(Name = "Reason for Disposal")]
        public string? ReasonForDisposal { get; set; }

        [Display(Name = "Book Value at Disposal")]
        [DataType(DataType.Currency)]
        public decimal? BookValue { get; set; }

        [Display(Name = "Disposal Value")]
        [DataType(DataType.Currency)]
        public decimal? DisposalValue { get; set; }

        [Display(Name = "Disposed To")]
        public string? DisposedTo { get; set; }

        [Display(Name = "Disposal Date")]
        public DateTime? DisposalDate { get; set; }

        [Display(Name = "Approved By")]
        public string? ApprovedBy { get; set; }

        [Display(Name = "Approval Date")]
        public DateTime? ApprovalDate { get; set; }

        [Display(Name = "Certificate of Disposal")]
        [Column(TypeName = "NUMBER(1)")]
        public bool HasDisposalCertificate { get; set; }

        [Display(Name = "Notes")]
        public string? Notes { get; set; }
        [Display(Name = "Deleted")]
        [Column("DELETED")]
        public int Deleted { get; set; }
        [Display(Name = "Status")]
        [Column("STATUS")]
        public string? Status { get; set; }
    }
}
