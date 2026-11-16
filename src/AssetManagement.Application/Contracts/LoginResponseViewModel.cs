using System.Text.Json.Serialization;
namespace AssetManagement.Application.Contracts;
public class LoginResponseViewModel
{
    [JsonPropertyName("email")]
    public string? Email { get; set; }
    [JsonPropertyName("displayName")]
    public string? DisplayName { get; set; }
    [JsonPropertyName("staffId")]
    public string? StaffId { get; set; }
    [JsonPropertyName("department")]
    public string? Department { get; set; }
    [JsonPropertyName("position")]
    public string? Position { get; set; }
    [JsonPropertyName("branchName")]
    public string? BranchName { get; set; }
    [JsonPropertyName("branchCode")]
    public string? BranchCode { get; set; }
    [JsonPropertyName("branchShortName")]
    public string? BranchShortName { get; set; }
    [JsonPropertyName("empCategory")]
    public string? EmpCategory { get; set; }
    [JsonPropertyName("status")]
    public string? Status { get; set; }
    [JsonPropertyName("proxy")]
    public string? Proxy { get; set; }
    [JsonPropertyName("roles")]
    public List<string> Roles { get; set; } = [];
    [JsonPropertyName("permissions")]
    public List<string> Permissions { get; set; } = [];
    [JsonPropertyName("accessToken")]
    public string? AccessToken { get; set; }
    [JsonPropertyName("refreshToken")]
    public string? RefreshToken { get; set; }
}
