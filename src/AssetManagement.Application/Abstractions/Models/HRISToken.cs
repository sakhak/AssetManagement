using System.Text.Json.Serialization;

namespace AssetManagement.Application.Abstractions.Models;
public class HRISToken
{
    [JsonPropertyName("scope")]
    public string? Scope { get; init; }

    [JsonPropertyName("access_token")]
    public string? AccessToken { get; init; }

    [JsonPropertyName("refresh_token")]
    public string? RefreshToken { get; init; }
}
