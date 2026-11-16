namespace AssetManagement.Application.Contracts;

/// <summary>The signed-in user as the API sees them right now (roles and permissions are read fresh on every request).</summary>
public class CurrentUserDto
{
    public string? Email { get; set; }
    public string? DisplayName { get; set; }
    public string? StaffId { get; set; }
    public string? Department { get; set; }
    public string? Position { get; set; }
    public string? BranchName { get; set; }
    public string? BranchCode { get; set; }
    public string? BranchShortName { get; set; }
    public string? EmpCategory { get; set; }
    public string? Proxy { get; set; }
    public List<string> Roles { get; set; } = [];
    public List<string> Permissions { get; set; } = [];
}
