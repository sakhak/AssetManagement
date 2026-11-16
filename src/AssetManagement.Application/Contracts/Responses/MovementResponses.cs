namespace AssetManagement.Application.Contracts.Responses;

public class AssetMovementResponse
{
    public int Id { get; set; }
    public int AssetId { get; set; }
    public AssetResponse? Asset { get; set; }
    public string? MovementType { get; set; }
    public string? SourceLocation { get; set; }
    public string? DestinationLocation { get; set; }
    public string? CurrentCustodian { get; set; }
    public string? CurrentCustodianId { get; set; }
    public string? CurrentCustodianEmail { get; set; }
    public string? NewCustodian { get; set; }
    public string? NewCustodianId { get; set; }
    public string? NewCustodianEmail { get; set; }
    public DateTime? RequestDate { get; set; }
    public DateTime? DispatchDate { get; set; }
    public DateTime? AcceptanceDate { get; set; }
    public DateTime? ExpectedReturnDate { get; set; }
    public string? Status { get; set; }
    public string? Comments { get; set; }
    public bool ApprovalRequired { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTime? ApprovalDate { get; set; }
    public string? TrackingCode { get; set; }
    public string? ApprovalReason { get; set; }
    public string? Authorizer { get; set; }
    public DateTime? SendApproveDate { get; set; }
}

public class RepairRecordResponse
{
    public int Id { get; set; }
    public int AssetId { get; set; }
    public int AssetMovementId { get; set; }
    public string? ServiceProvider { get; set; }
    public string? IssueDescription { get; set; }
    public string? RepairStatus { get; set; }
    public string? Diagnosis { get; set; }
    public decimal? RepairCost { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? CompletionDate { get; set; }
    public string? Technician { get; set; }
    public string? Notes { get; set; }
}

public class DisposalRecordResponse
{
    public int Id { get; set; }
    public int AssetId { get; set; }
    public int AssetMovementId { get; set; }
    public string? DisposalMethod { get; set; }
    public string? ReasonForDisposal { get; set; }
    public decimal? BookValue { get; set; }
    public decimal? DisposalValue { get; set; }
    public string? DisposedTo { get; set; }
    public DateTime? DisposalDate { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTime? ApprovalDate { get; set; }
    public bool HasDisposalCertificate { get; set; }
    public string? Notes { get; set; }
    public string? Status { get; set; }
}

public class MovementDetailsResponse
{
    public AssetMovementResponse AssetMovement { get; set; } = null!;
    public RepairRecordResponse? RepairRecord { get; set; }
    public DisposalRecordResponse? DisposalRecord { get; set; }
}
