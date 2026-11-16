using System.Text.Json.Serialization;
namespace AssetManagement.Application.Contracts;
public class UserStatusViewModel
{
    [JsonPropertyName("id")]
    public int Id { get; set; }
    [JsonPropertyName("specialUser")]
    public string? SpecialUser { get; set; }
    [JsonPropertyName("remark")]
    public string? Remark { get; set; }
    [JsonPropertyName("accountStatus")]
    public string? AccountStatus { get; set; }
}
