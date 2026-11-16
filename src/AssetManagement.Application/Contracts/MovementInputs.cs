namespace AssetManagement.Application.Contracts;

public class MovementInput
{
    public int Id { get; set; }
    public int AssetId { get; set; }
    public string? SourceLocation { get; set; }
    public string? DestinationLocation { get; set; }
    public string? CurrentCustodian { get; set; }
    public string? CurrentCustodianId { get; set; }
    public string? CurrentCustodianEmail { get; set; }
    public string? NewCustodian { get; set; }
    public string? NewCustodianId { get; set; }
    public string? NewCustodianEmail { get; set; }
    public DateTime? DispatchDate { get; set; }
    public DateTime? ExpectedReturnDate { get; set; }
    public string? Comments { get; set; }
    public string? Authorizer { get; set; }
}

public class RepairInput
{
    public string? ServiceProvider { get; set; }
    public string? IssueDescription { get; set; }
    public decimal? RepairCost { get; set; }
    public DateTime? CompletionDate { get; set; }
    public string? Notes { get; set; }
}

public class DisposalInput
{
    public string? DisposalMethod { get; set; }
    public string? ReasonForDisposal { get; set; }
    public decimal? DisposalValue { get; set; }
    public DateTime? DisposalDate { get; set; }
    public string? ApprovedBy { get; set; }
}
