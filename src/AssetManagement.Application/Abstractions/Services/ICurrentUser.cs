namespace AssetManagement.Application.Abstractions.Services;

public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    string? Email { get; }
    string? StaffId { get; }
    string? DisplayName { get; }
    string? BranchCode { get; }
}
