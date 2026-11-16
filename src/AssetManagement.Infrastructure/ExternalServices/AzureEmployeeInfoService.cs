using System.Net.Http.Headers;
using System.Text.Json;
using AssetManagement.Application.Abstractions.Models;
using AssetManagement.Application.Abstractions.Services;
using Microsoft.Extensions.Logging;

namespace AssetManagement.Infrastructure.ExternalServices;

public sealed class AzureEmployeeInfoService(IHttpClientFactory httpClientFactory, ILogger<AzureEmployeeInfoService> logger)
    : IAzureEmployeeService
{
    public const string ClientName = "Azure";
    private const string Select = "employeeid,department,officelocation,jobtitle,displayName,givenName,identities,userPrincipalName,surname,birthday,mobilePhone";

    public async Task<EmployeeAzure?> GetEmployeeInfoAsync(string email, string accessToken)
    {
        logger.LogInformation("Getting employee info from Azure for {Email}", email);

        var client = httpClientFactory.CreateClient(ClientName);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var response = await client.GetAsync($"{email}?$select={Select}");
        if (!response.IsSuccessStatusCode) return null;

        await using var stream = await response.Content.ReadAsStreamAsync();
        return await JsonSerializer.DeserializeAsync<EmployeeAzure>(stream);
    }

    public async Task<EmployeeAzure?> GetMyEmployeeInfoAsync(string accessToken)
    {
        logger.LogInformation("Getting employee info from Azure via /me");

        var client = httpClientFactory.CreateClient(ClientName);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var response = await client.GetAsync($"https://graph.microsoft.com/v1.0/me?$select={Select}");
        if (!response.IsSuccessStatusCode) return null;

        await using var stream = await response.Content.ReadAsStreamAsync();
        return await JsonSerializer.DeserializeAsync<EmployeeAzure>(stream);
    }
}
