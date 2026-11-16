using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Rules;

namespace AssetManagement.Domain.Entities
{
    [Table("ASSET_MOVEMENTS")]
    public class AssetMovement
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Asset Id")]
        public int AssetId { get; set; }
        public Asset? Asset { get; set; }

        [Display(Name = "Movement Type")]
        public string? MovementType { get; set; } // Transfer, Repair, Disposal

        [Required]
        [Display(Name = "Source Location")]
        public string? SourceLocation { get; set; }

        [Required]
        [Display(Name = "Destination Location")]
        public string? DestinationLocation { get; set; }

        [Required]
        [Display(Name = "Custodian")]
        public string? CurrentCustodian { get; set; }

        [Display(Name = "Current Id")]
        public string? CurrentCustodianId { get; set; }
        [Display(Name = "Current Email")]
        public string? CurrentCustodianEmail { get; set; }

        [Display(Name = "New Custodian")]
        public string? NewCustodian { get; set; }
        [Display(Name = "New Custodian Id")]
        public string? NewCustodianId { get; set; }
        [Display(Name = "New Custodian Email")]
        public string? NewCustodianEmail { get; set; }

        [Display(Name = "Request Date")]
        public DateTime? RequestDate { get; set; } = DateTime.Now;

        [Display(Name = "Dispatch Date")]
        public DateTime? DispatchDate { get; set; }

        [Display(Name = "Acceptance Date")]
        public DateTime? AcceptanceDate { get; set; }

        [Display(Name = "Expected Return Date")]
        public DateTime? ExpectedReturnDate { get; set; }

        [Display(Name = "Status")]
        public string? Status { get; set; } = "Pending"; // Pending, Dispatched, Accepted, Rejected, Completed

        [Display(Name = "Comments")]
        public string? Comments { get; set; }

        [Display(Name = "Approval Required")]
        [Column(TypeName = "NUMBER(1)")]
        public bool ApprovalRequired { get; set; }

        [Display(Name = "Approved By")]
        public string? ApprovedBy { get; set; }

        [Display(Name = "Approval Date")]
        public DateTime? ApprovalDate { get; set; }

        // Tracking code for QR scanning
        [Required]
        [Display(Name = "Tracking Code")]
        public string? TrackingCode { get; set; } = Guid.NewGuid().ToString("N");
       
        [Display(Name = "Deleted")]
        [Column("DELETED")]
        public int? Deleted { get; set; } = 0;
        [Display(Name = "Approval Reason")]
        [Column("APPROVALREASON")]
        public string? ApprovalReason { get; set; }
        [Display(Name = "Authorizer")]
        [Column("AUTHORIZER")]
        public string? Authorizer { get; set; }
        [Display(Name = "Send To Approve Date")]
        [Column("SENDAPPROVEDATE")]
        public DateTime? SendApproveDate { get; set; }

        public bool AwaitingApproval => ApprovalRequired && ApprovalDate == null;

        public bool CanBeDispatched => Status is MovementStatus.Pending or MovementStatus.PendingApproval or ApprovalStatus.Approved;

        public void SendToApprove(string? authorizer)
        {
            Authorizer = authorizer;
            SendApproveDate = DateTime.Now;
            Status = ApprovalStatus.PendingApproval;
        }

        public void AppendComments(string? comments)
        {
            if (string.IsNullOrEmpty(comments)) return;
            Comments = string.IsNullOrEmpty(Comments) ? comments : Comments + Environment.NewLine + comments;
        }

        public void Dispatch(string? comments)
        {
            Status = MovementStatus.Dispatched;
            DispatchDate = DateTime.Now;
            AppendComments(comments);
            Asset!.Status = MovementRules.AssetStatusFor(MovementType, MovementStatus.Dispatched);
        }

        public void Accept(string acceptedBy, string? comments)
        {
            Status = MovementStatus.Accepted;
            AcceptanceDate = DateTime.Now;
            if (MovementType == Constants.MovementType.Transfer) NewCustodian = acceptedBy;
            AppendComments(comments);

            switch (MovementType)
            {
                case Constants.MovementType.Transfer:
                    Asset!.Status = AssetStatus.InUse;
                    Asset.Location = DestinationLocation!;
                    break;
                case Constants.MovementType.Repair:
                    Asset!.Status = AssetStatus.Maintenance;
                    break;
                case Constants.MovementType.Disposal:
                    Asset!.Status = AssetStatus.PendingDisposal;
                    break;
            }
        }

        public void ApplyDisposalDecision(DisposalRecord disposal, string? reason)
        {
            ApprovalDate = disposal.ApprovalDate;
            ApprovedBy = disposal.ApprovedBy;
            Status = disposal.Status;
            ApprovalReason = reason;
        }
    }
}