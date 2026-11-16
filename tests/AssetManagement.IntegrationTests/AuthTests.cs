using System.Net;
using System.Net.Http.Json;
using AssetManagement.Application.Abstractions.Models;
using AssetManagement.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.IntegrationTests;

public class AuthTests(ApiWebApplicationFactory factory) : IClassFixture<ApiWebApplicationFactory>
{
    [Fact]
    public async Task Api_WithoutToken_ReturnsUnauthorizedResultBody()
    {
        var response = await factory.CreateClient().GetAsync("/api/Asset");
        var body = await response.ReadAsync();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.GetProperty("succeeded").GetBoolean().Should().BeFalse();
        body.GetProperty("status").GetInt32().Should().Be(401);
    }

    [Fact]
    public async Task Api_WithGarbageToken_ReturnsInvalidTokenResult()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", "not-a-jwt");

        var body = await (await client.GetAsync("/api/Asset")).ReadAsync();

        body.GetProperty("message").GetString().Should().Be("Invalid token");
    }

    [Fact]
    public async Task Login_WithEmptyToken_ReturnsBadRequestProblem()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { token = "" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadAsync()).GetProperty("message").GetString().Should().Be("Token is missing.");
    }

    [Fact]
    public async Task Login_WithInvalidAzureToken_ReturnsUnauthorized()
    {
        factory.Azure.Employee = null;

        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { token = "abc" });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_Success_IssuesTokenThatUnlocksTheApi()
    {
        await factory.SeedAsync(async db => await db.Database.EnsureCreatedAsync());
        factory.Azure.Employee = new EmployeeAzure { EmployeeId = "42", UserPrincipalName = "jane@lolc.com", DisplayName = "Jane" };
        factory.Hris.Employee = new EmployeeHris { StaffId = "000042", FirstName = "Jane", LastName = "Doe", Branch = "Head Office" };
        var client = factory.CreateClient();

        var login = await client.PostAsJsonAsync("/api/auth/login", new { token = "azure-token" });
        var loginBody = await login.ReadAsync();
        var accessToken = loginBody.GetProperty("data").GetProperty("accessToken").GetString();

        login.StatusCode.Should().Be(HttpStatusCode.OK);
        loginBody.GetProperty("data").GetProperty("staffId").GetString().Should().Be("000042");

        client.DefaultRequestHeaders.Authorization = new("Bearer", accessToken);
        var list = await client.GetAsync("/api/Asset");

        (await list.ReadAsync()).GetProperty("succeeded").GetBoolean().Should().BeTrue();
    }
}
