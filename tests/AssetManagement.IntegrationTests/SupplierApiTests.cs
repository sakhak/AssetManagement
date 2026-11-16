using System.Net;
using System.Net.Http.Json;
using AssetManagement.IntegrationTests.Support;

namespace AssetManagement.IntegrationTests;

public class SupplierApiTests(ApiWebApplicationFactory factory) : IClassFixture<ApiWebApplicationFactory>
{
    private async Task<HttpClient> ApiClientAsync(string email, params string[] keys)
    {
        await factory.SeedPermissionsAsync(email, keys);
        return factory.CreateAuthenticatedClient(email);
    }

    [Fact]
    public async Task Api_Crud_AndPermissions()
    {
        var reader = await ApiClientAsync("sup.reader@lolc.com");
        var manager = await ApiClientAsync("sup.manager@lolc.com", "SUPPLIER_MANAGE");

        var payload = new { fullName = "Acme", addressLine1 = "Phnom Penh", phoneNumber = "012345678" };

        (await (await reader.PostAsJsonAsync("/api/Supplier", payload)).ReadAsync())
            .GetProperty("status").GetInt32().Should().Be(403);

        var created = await manager.PostAsJsonAsync("/api/Supplier", payload);
        created.StatusCode.Should().Be(HttpStatusCode.OK);
        var id = (await created.ReadAsync()).GetProperty("data").GetProperty("id").GetGuid();

        (await manager.PostAsJsonAsync("/api/Supplier", payload)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await manager.PostAsJsonAsync("/api/Supplier", new { fullName = "", addressLine1 = "x" })).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await reader.GetAsync($"/api/Supplier/{id}")).StatusCode.Should().Be(HttpStatusCode.OK);
        var listed = await (await reader.GetAsync("/api/Supplier?search=Acme")).ReadAsync();
        listed.GetProperty("data").GetArrayLength().Should().BeGreaterThan(0);

        var put = await manager.PutAsJsonAsync($"/api/Supplier/{id}", new { fullName = "Acme Ltd", addressLine1 = "PP", phoneNumber = "012345678", active = true });
        put.StatusCode.Should().Be(HttpStatusCode.OK);

        var patch = await manager.PatchAsJsonAsync($"/api/Supplier/{id}/status", new { active = false });
        patch.StatusCode.Should().Be(HttpStatusCode.OK);

        (await reader.GetAsync($"/api/Supplier/{Guid.NewGuid()}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
