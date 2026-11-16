using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;

namespace AssetManagement.Infrastructure.Options;

public sealed class HrisOptions
{
    public const string SectionName = "AppSettings";

    [ConfigurationKeyName("client_id")] [Required] public string ClientId { get; set; } = string.Empty;
    [ConfigurationKeyName("client_secret")] [Required] public string ClientSecret { get; set; } = string.Empty;
    [ConfigurationKeyName("HRISUrl")] public string BaseUrl { get; set; } = "https://lolccambodiaapi.peopleshr.com/";
}
