using System.Text.Json.Serialization;

namespace AssetManagement.Application.Abstractions.Models;
public class EmployeeHris
{
    [JsonPropertyName("staff_id")]
    public string? StaffId { get; set; }

    [JsonPropertyName("courtesy")]
    public string? Courtesy { get; set; }
    [JsonPropertyName("branch_code")]
    public string? BranchCode { get; set; }
    [JsonPropertyName("branch")]
    public string? Branch { get; set; }
    [JsonPropertyName("department")]
    public string? Department { get; set; }
    [JsonPropertyName("first_name")]
    public string? FirstName { get; set; }

    [JsonPropertyName("last_name")]
    public string? LastName { get; set; }

    [JsonPropertyName("fullname_kh")]
    public string? FullnameKh { get; set; }

    [JsonPropertyName("gender")]
    public string? Gender { get; set; }

    [JsonPropertyName("marital_status")]
    public string? MaritalStatus { get; set; }

    [JsonPropertyName("post_title")]
    public string? PostTitle { get; set; }

    [JsonPropertyName("mobile")]
    public string? Mobile { get; set; }

    [JsonPropertyName("date_employ")]
    public string? DateJoin { get; set; }

    [JsonPropertyName("date_resigned")]
    public string? DateResigned { get; set; }

    [JsonPropertyName("emp_category")]
    public string? EmpCategory { get; set; }

    [JsonPropertyName("email")]
    public string? Email { get; set; }

    public override string ToString()
    {
        return $"""
                Staff ID: {StaffId ?? "N/A"}
                Courtesy: {Courtesy ?? "N/A"}
                First Name: {FirstName ?? "N/A"}
                Last Name: {LastName ?? "N/A"}
                Full Name (Khmer): {FullnameKh ?? "N/A"}
                Gender: {Gender ?? "N/A"}
                Marital Status: {MaritalStatus ?? "N/A"}
                Post Title: {PostTitle ?? "N/A"}
                Date Resigned: {DateResigned}
                """;
    }
}