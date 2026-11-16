using System.Net.Http.Headers;
using AssetManagement.Application.Abstractions.Models;
using AssetManagement.Application.Abstractions.Services;
using AssetManagement.Domain.Entities;
using AssetManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AssetManagement.IntegrationTests.Support;

public class ApiWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = Guid.NewGuid().ToString();

    public FakeAzureEmployeeService Azure { get; } = new();
    public FakeHrisEmployeeService Hris { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = "integration-test-signing-key-0123456789-abcdef",
            ["Jwt:Issuer"] = "TestIssuer",
            ["Jwt:Audience"] = "TestAudience",
            ["Jwt:ExpireMinutes"] = "60",
            ["AppSettings:client_id"] = "test-client",
            ["AppSettings:client_secret"] = "test-secret",
            ["AzureADB2C:Instance"] = "https://login.microsoftonline.com/",
            ["AzureADB2C:TenantId"] = "00000000-0000-0000-0000-000000000000",
            ["AzureADB2C:ClientId"] = "00000000-0000-0000-0000-000000000001",
            ["AzureADB2C:ClientSecret"] = "test",
            ["AzureADB2C:CallbackPath"] = "/signin-oidc",
            ["Mobile:MinimumAppVersion"] = "1.2.0",
            ["Mobile:LatestAppVersion"] = "1.5.0",
            ["Mobile:UpdateUrl"] = "https://example.test/app",
            ["SystemLog:Directory"] = Path.Combine(Path.GetTempPath(), "assetmanagement-tests", "logs")
        }));

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<AppDbContext>();
            services.AddDbContext<AppDbContext>(options => options
                .UseInMemoryDatabase(_dbName)
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));

            services.RemoveAll<IAzureEmployeeService>();
            services.RemoveAll<IHrisEmployeeService>();
            services.AddSingleton<IAzureEmployeeService>(Azure);
            services.AddSingleton<IHrisEmployeeService>(Hris);

            services.AddAuthentication()
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });
            services.PostConfigure<AuthenticationOptions>(o =>
            {
                o.DefaultScheme = TestAuthHandler.SchemeName;
                o.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                o.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                o.DefaultForbidScheme = TestAuthHandler.SchemeName;
            });

            services.RemoveAll<IDocumentNumberGenerator>();
            services.AddSingleton<IDocumentNumberGenerator>(new InMemoryDocumentNumbers());
        });
    }

    public async Task SeedAsync(Func<AppDbContext, Task> seed)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync();
        await seed(db);
        await db.SaveChangesAsync();
    }

    public HttpClient CreateAuthenticatedClient(string email = "tester@lolc.com")
    {
        using var scope = Services.CreateScope();
        var token = scope.ServiceProvider.GetRequiredService<IJwtTokenService>()
            .GenerateToken(new User { Id = 1, Mail = email, StaffId = "000001" }).AccessToken;

        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}

public sealed class FakeAzureEmployeeService : IAzureEmployeeService
{
    public EmployeeAzure? Employee { get; set; }

    public Task<EmployeeAzure?> GetEmployeeInfoAsync(string email, string accessToken) => Task.FromResult(Employee);

    public Task<EmployeeAzure?> GetMyEmployeeInfoAsync(string accessToken) => Task.FromResult(Employee);
}

public sealed class FakeHrisEmployeeService : IHrisEmployeeService
{
    public EmployeeHris? Employee { get; set; }

    public Task<EmployeeHris?> GetEmployeeInfoAsync(string staffId) => Task.FromResult(Employee);
}

public sealed class InMemoryDocumentNumbers : IDocumentNumberGenerator
{
    private int _po;
    private int _grn;

    public Task<string> NextPurchaseOrderNumberAsync(CancellationToken ct) =>
        Task.FromResult($"PO_{Interlocked.Increment(ref _po)}");

    public Task<string> NextGoodsReceiptNumberAsync(CancellationToken ct) =>
        Task.FromResult($"GRN_{Interlocked.Increment(ref _grn)}");
}
