using System.Text.Json.Serialization;

namespace AssetManagement.Application.Abstractions.Models;
public class HRISReponse
{
    [JsonPropertyName("status")]
    public string? Status { get; set; }
    [JsonPropertyName("result")]
    public List<EmployeeHris>? Result { get; set; }
}
