using System.Text.Json.Serialization;

namespace AssetManagement.Application.Abstractions.Models;
public class EmployeeAzure
{
    [JsonPropertyName("employeeId")]
    public string? EmployeeId { get; init; }
    [JsonPropertyName("department")]
    public string? Department { get; init; }
    [JsonPropertyName("officeLocation")]
    public string? OfficeLocation { get; init; }
    [JsonPropertyName("jobTitle")]
    public string? JobTitle { get; init; }
    [JsonPropertyName("displayName")]
    public string? DisplayName { get; init; }
    [JsonPropertyName("givenName")]
    public string? GivenName { get; init; }
    [JsonPropertyName("userPrincipalName")]
    public string? UserPrincipalName { get; init; }
    [JsonPropertyName("surname")]
    public string? Surname { get; init; }
    [JsonPropertyName("birthday")]
    public DateTime? Birthday { get; init; }
    [JsonPropertyName("mobilePhone")]
    public string? MobilePhone { get; init; }

    public override string ToString()
    {
        return $"""
                Staff ID: {EmployeeId ?? "N/A"}
                Department: {Department ?? "N/A"}
                OfficeLocation: {OfficeLocation ?? "N/A"}
                JobTitle: {JobTitle ?? "N/A"}
                DisplayName: {DisplayName ?? "N/A"}
                GivenName: {GivenName ?? "N/A"}
                UserPrincipalName: {UserPrincipalName ?? "N/A"}
                Surname: {Surname ?? "N/A"}
                MobilePhone: {MobilePhone ?? "N/A"}
                """;
    }
}

