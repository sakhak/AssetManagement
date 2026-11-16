using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using AssetManagement.Application.Abstractions.Models;
using AssetManagement.Application.Abstractions.Services;
using AssetManagement.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AssetManagement.Infrastructure.ExternalServices;

public sealed class HrisEmployeeInfoService(
    IHttpClientFactory httpClientFactory,
    IOptions<HrisOptions> options,
    ILogger<HrisEmployeeInfoService> logger) : IHrisEmployeeService
{
    public const string ClientName = "HRIS";

    public async Task<EmployeeHris?> GetEmployeeInfoAsync(string staffId)
    {
        try
        {
            staffId = staffId.PadLeft(6, '0');
            var token = await GetTokenAsync();
            if (token?.AccessToken == null) return null;

            return await GetEmployeeAsync(token.AccessToken, staffId);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error while fetching user from HRIS staffId={StaffId}", staffId);
            throw;
        }
    }

    private async Task<HRISToken?> GetTokenAsync()
    {
        var client = httpClientFactory.CreateClient(ClientName);

        using var content = new StringContent(
            JsonSerializer.Serialize(new
            {
                client_id = options.Value.ClientId,
                client_secret = options.Value.ClientSecret
            }),
            Encoding.UTF8, "application/json");

        var response = await client.PostAsync("common/token/issue", content);
        if (!response.IsSuccessStatusCode) return null;

        await using var stream = await response.Content.ReadAsStreamAsync();
        return await JsonSerializer.DeserializeAsync<HRISToken>(stream);
    }

    private async Task<EmployeeHris?> GetEmployeeAsync(string accessToken, string staffId)
    {
        var client = httpClientFactory.CreateClient(ClientName);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(accessToken);

        var response = await client.GetAsync(
            $"CommonAPI/v9/dynamic-service?datasource=commonapi:get-employee-data&digest=staff&emp_no={staffId}");
        if (!response.IsSuccessStatusCode) return null;

        await using var stream = await response.Content.ReadAsStreamAsync();
        var hris = await JsonSerializer.DeserializeAsync<HRISReponse>(stream);
        return hris?.Result?.FirstOrDefault();
    }
}
