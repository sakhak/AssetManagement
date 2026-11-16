using System.Text.RegularExpressions;
using AssetManagement.IntegrationTests.Support;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AssetManagement.IntegrationTests.Support;

public static class PageClient
{
    public static HttpClient CreatePageClient(this ApiWebApplicationFactory factory, string user = "page.user@lolc.com", params string[] permissions)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add(TestAuthHandler.UserHeader, user);
        client.DefaultRequestHeaders.Add(TestAuthHandler.PermissionsHeader, string.Join(',', permissions));
        return client;
    }

    public static async Task<string> GetHtmlAsync(this HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        var html = await response.Content.ReadAsStringAsync();
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK, $"GET {url}: {(html.Length > 1500 ? html[..1500] : html)}");
        return html;
    }

    public static async Task<HttpResponseMessage> PostFormAsync(this HttpClient client, string url, IEnumerable<KeyValuePair<string, string>> fields, string? tokenFrom = null)
    {
        var html = await client.GetHtmlAsync(tokenFrom ?? url);
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        token.Should().NotBeNullOrEmpty($"antiforgery token on {tokenFrom ?? url}");

        var body = fields.Append(new("__RequestVerificationToken", token));
        return await client.PostAsync(url, new FormUrlEncodedContent(body));
    }

    public static string RedirectTarget(this HttpResponseMessage response) =>
        response.Headers.Location?.OriginalString ?? string.Empty;
}
