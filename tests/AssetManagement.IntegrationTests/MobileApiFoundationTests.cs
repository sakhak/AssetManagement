using System.Net;
using System.Text.Json;
using AssetManagement.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssetManagement.IntegrationTests;

public class MobileApiFoundationTests(ApiWebApplicationFactory factory) : IClassFixture<ApiWebApplicationFactory>
{
    private static MultipartFormDataContent AssetForm(string number, string name = "Phone")
    {
        return new MultipartFormDataContent
        {
            { new StringContent(number), "AssetNumber" },
            { new StringContent(name), "AssetName" },
            { new StringContent("IT"), "Department" },
            { new StringContent("Mobile test asset"), "Description" },
            { new StringContent("In Use"), "Status" },
            { new StringContent("Head Office"), "Location" },
            { new StringContent("300"), "PurchaseCost" }
        };
    }

    private static HttpRequestMessage Post(string url, HttpContent content, string? key)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = content };
        if (key is not null) request.Headers.Add("Idempotency-Key", key);
        return request;
    }

    private async Task<int> CountAssetsAsync(string number)
    {
        using var scope = factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<AssetManagement.Infrastructure.Persistence.AppDbContext>()
            .Assets.CountAsync(a => a.AssetNumber == number);
    }

    [Fact]
    public async Task Swagger_IsServed_WithBearerAuth_AndTheMobileEndpoints()
    {
        var client = factory.CreateClient();

        var json = await client.GetStringAsync("/swagger/v1/swagger.json");
        using var doc = JsonDocument.Parse(json);
        var paths = doc.RootElement.GetProperty("paths");

        paths.TryGetProperty("/api/AssetCategory", out _).Should().BeTrue();
        paths.TryGetProperty("/api/Meta/version", out _).Should().BeTrue();
        paths.TryGetProperty("/api/Auth/me", out _).Should().BeTrue();
        paths.EnumerateObject().Select(p => p.Name).Should().OnlyContain(p => p.StartsWith("/api/"));
        doc.RootElement.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer").GetProperty("scheme").GetString().Should().Be("bearer");

        var assetPost = paths.GetProperty("/api/Asset").GetProperty("post").GetProperty("parameters").EnumerateArray()
            .Select(p => p.GetProperty("name").GetString());
        assetPost.Should().Contain("Idempotency-Key");

        (await client.GetAsync("/swagger/index.html")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task MetaVersion_IsAnonymous_AndTellsOldAppsToUpdate()
    {
        var client = factory.CreateClient();

        var plain = await (await client.GetAsync("/api/Meta/version")).ReadAsync();
        plain.GetProperty("data").GetProperty("apiVersion").GetString().Should().Be("1");
        plain.GetProperty("data").GetProperty("minimumAppVersion").GetString().Should().Be("1.2.0");
        plain.GetProperty("data").GetProperty("serverTimeUtc").GetDateTime().Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        plain.GetProperty("data").TryGetProperty("updateRequired", out var none).Should().BeTrue();
        none.ValueKind.Should().Be(JsonValueKind.Null);

        async Task<JsonElement> WithVersion(string version)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/api/Meta/version");
            request.Headers.Add("X-App-Version", version);
            return (await (await client.SendAsync(request)).ReadAsync()).GetProperty("data");
        }

        var old = await WithVersion("1.1.0");
        old.GetProperty("updateRequired").GetBoolean().Should().BeTrue();
        old.GetProperty("updateAvailable").GetBoolean().Should().BeTrue();

        var supported = await WithVersion("1.3.0+12");
        supported.GetProperty("updateRequired").GetBoolean().Should().BeFalse();
        supported.GetProperty("updateAvailable").GetBoolean().Should().BeTrue();

        var latest = await WithVersion("1.5.0");
        latest.GetProperty("updateAvailable").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public async Task Me_ReturnsThePermissionsOfTheCaller()
    {
        await factory.SeedPermissionsAsync("me.user@lolc.com", "ASSET_EDIT", "CATEGORY_MANAGE");
        var client = factory.CreateAuthenticatedClient("me.user@lolc.com");

        var body = await (await client.GetAsync("/api/Auth/me")).ReadAsync();

        body.GetProperty("succeeded").GetBoolean().Should().BeTrue();
        body.GetProperty("data").GetProperty("email").GetString().Should().Be("me.user@lolc.com");
        body.GetProperty("data").GetProperty("permissions").EnumerateArray().Select(p => p.GetString())
            .Should().BeEquivalentTo("ASSET_EDIT", "CATEGORY_MANAGE");

        var anonymous = await (await factory.CreateClient().GetAsync("/api/Auth/me")).ReadAsync();
        anonymous.GetProperty("succeeded").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public async Task IdempotentCreate_ReplaysTheFirstResponse_AndCreatesOnce()
    {
        var client = factory.CreateAuthenticatedClient("idem.one@lolc.com");
        var key = Guid.NewGuid().ToString();

        var first = await client.SendAsync(Post("/api/Asset", AssetForm("IDEM-001"), key));
        var second = await client.SendAsync(Post("/api/Asset", AssetForm("IDEM-001"), key));

        first.StatusCode.Should().Be(HttpStatusCode.OK);
        first.Headers.Contains("Idempotent-Replayed").Should().BeFalse();
        second.StatusCode.Should().Be(HttpStatusCode.OK);
        second.Headers.GetValues("Idempotent-Replayed").Should().Equal("true");

        var firstBody = await first.ReadAsync();
        var secondBody = await second.ReadAsync();
        secondBody.GetProperty("data").GetProperty("id").GetInt32().Should().Be(firstBody.GetProperty("data").GetProperty("id").GetInt32());
        (await CountAssetsAsync("IDEM-001")).Should().Be(1);
    }

    [Fact]
    public async Task IdempotentCreate_SameKeyDifferentBody_IsConflict()
    {
        var client = factory.CreateAuthenticatedClient("idem.two@lolc.com");
        var key = Guid.NewGuid().ToString();

        await client.SendAsync(Post("/api/Asset", AssetForm("IDEM-002", "Phone"), key));
        var other = await client.SendAsync(Post("/api/Asset", AssetForm("IDEM-002", "Tablet"), key));

        other.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await other.ReadAsync()).GetProperty("succeeded").GetBoolean().Should().BeFalse();
        (await CountAssetsAsync("IDEM-002")).Should().Be(1);
    }

    [Fact]
    public async Task IdempotentCreate_FailedRequestIsNotRemembered_SoTheKeyCanBeRetried()
    {
        var client = factory.CreateAuthenticatedClient("idem.three@lolc.com");
        var key = Guid.NewGuid().ToString();

        var invalid = await client.SendAsync(Post("/api/Asset", new MultipartFormDataContent { { new StringContent("IDEM-003"), "AssetNumber" } }, key));
        invalid.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var retry = await client.SendAsync(Post("/api/Asset", AssetForm("IDEM-003"), key));
        retry.StatusCode.Should().Be(HttpStatusCode.OK);
        retry.Headers.Contains("Idempotent-Replayed").Should().BeFalse();
        (await CountAssetsAsync("IDEM-003")).Should().Be(1);
    }

    [Fact]
    public async Task IdempotencyKey_IsScopedPerUser_AndMustBeWellFormed()
    {
        var key = Guid.NewGuid().ToString();
        var a = factory.CreateAuthenticatedClient("idem.a@lolc.com");
        var b = factory.CreateAuthenticatedClient("idem.b@lolc.com");

        var fromA = await a.SendAsync(Post("/api/Asset", AssetForm("IDEM-004A"), key));
        var fromB = await b.SendAsync(Post("/api/Asset", AssetForm("IDEM-004B"), key));

        fromA.StatusCode.Should().Be(HttpStatusCode.OK);
        fromB.StatusCode.Should().Be(HttpStatusCode.OK);
        fromB.Headers.Contains("Idempotent-Replayed").Should().BeFalse();

        var bad = await a.SendAsync(Post("/api/Asset", AssetForm("IDEM-004C"), "short"));
        bad.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await CountAssetsAsync("IDEM-004C")).Should().Be(0);
    }

    [Fact]
    public async Task WithoutTheHeader_RequestsBehaveAsBefore()
    {
        var client = factory.CreateAuthenticatedClient("idem.none@lolc.com");

        (await client.SendAsync(Post("/api/Asset", AssetForm("IDEM-005"), null))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await client.SendAsync(Post("/api/Asset", AssetForm("IDEM-005"), null))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await CountAssetsAsync("IDEM-005")).Should().Be(2);
    }

    [Fact]
    public async Task AssetSync_UpdatedSince_IncludesDeletedAssets()
    {
        var client = factory.CreateAuthenticatedClient("sync.user@lolc.com");
        var created = await (await client.PostAsync("/api/Asset", AssetForm("SYNC-001"))).ReadAsync();
        var id = created.GetProperty("data").GetProperty("id").GetInt32();
        var since = Uri.EscapeDataString(DateTime.Now.AddSeconds(-1).ToString("s"));

        (await client.DeleteAsync($"/api/Asset/{id}")).StatusCode.Should().Be(HttpStatusCode.OK);

        var plain = await (await client.GetAsync("/api/Asset?pageSize=50&search=SYNC-001&searchBy=AssetNumber")).ReadAsync();
        plain.GetProperty("data").EnumerateArray().Should().BeEmpty("a normal list hides deleted assets");

        var sync = await (await client.GetAsync($"/api/Asset?pageSize=50&updatedSince={since}")).ReadAsync();
        var item = sync.GetProperty("data").EnumerateArray().Single(a => a.GetProperty("id").GetInt32() == id);
        item.GetProperty("deleted").GetInt32().Should().Be(1);
    }
}
