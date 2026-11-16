using System.Net;
using System.Net.Http.Json;
using AssetManagement.Domain.Entities;
using AssetManagement.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssetManagement.IntegrationTests;

public class AssetCategoryTests(ApiWebApplicationFactory factory) : IClassFixture<ApiWebApplicationFactory>
{
    private static KeyValuePair<string, string> F(string k, string v) => new(k, v);

    private async Task<HttpClient> ApiClientAsync(string email, params string[] keys)
    {
        await factory.SeedPermissionsAsync(email, keys);
        return factory.CreateAuthenticatedClient(email);
    }

    [Fact]
    public async Task Api_Crud_Sync_AndPermissions()
    {
        var reader = await ApiClientAsync("cat.reader@lolc.com");
        var manager = await ApiClientAsync("cat.manager@lolc.com", "CATEGORY_MANAGE");

        (await (await reader.PostAsJsonAsync("/api/AssetCategory", new { code = "IT", name = "IT" })).ReadAsync())
            .GetProperty("status").GetInt32().Should().Be(403);

        var created = await manager.PostAsJsonAsync("/api/AssetCategory", new { code = "api-it", name = "IT Equipment", description = "d" });
        created.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await created.ReadAsync();
        var id = body.GetProperty("data").GetProperty("id").GetInt32();
        body.GetProperty("data").GetProperty("code").GetString().Should().Be("API-IT");

        (await manager.PostAsJsonAsync("/api/AssetCategory", new { code = "API-IT", name = "Dup" })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await manager.PostAsJsonAsync("/api/AssetCategory", new { code = "bad code", name = "x" })).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var listed = await (await reader.GetAsync("/api/AssetCategory")).ReadAsync();
        listed.GetProperty("data").EnumerateArray().Select(c => c.GetProperty("code").GetString()).Should().Contain("API-IT");

        var since = Uri.EscapeDataString(DateTime.Now.AddMinutes(-1).ToString("s"));
        var put = await manager.PutAsJsonAsync($"/api/AssetCategory/{id}", new { code = "API-IT", name = "Technology", active = false });
        put.StatusCode.Should().Be(HttpStatusCode.OK);

        var active = await (await reader.GetAsync("/api/AssetCategory")).ReadAsync();
        active.GetProperty("data").EnumerateArray().Select(c => c.GetProperty("code").GetString()).Should().NotContain("API-IT");

        var sync = await (await reader.GetAsync($"/api/AssetCategory?updatedSince={since}")).ReadAsync();
        var synced = sync.GetProperty("data").EnumerateArray().Single(c => c.GetProperty("code").GetString() == "API-IT");
        synced.GetProperty("status").GetString().Should().Be("INACTIVE");
        synced.GetProperty("name").GetString().Should().Be("Technology");

        (await reader.GetAsync("/api/AssetCategory/99999")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Api_AssignCategoryToAsset_AndAssetResponseCarriesIt()
    {
        var editor = await ApiClientAsync("cat.editor@lolc.com", "ASSET_EDIT", "CATEGORY_MANAGE");
        var created = await (await editor.PostAsJsonAsync("/api/AssetCategory", new { code = "ASSIGN", name = "Assignable" })).ReadAsync();
        var categoryId = created.GetProperty("data").GetProperty("id").GetInt32();

        int assetId = 0;
        await factory.SeedAsync(async db =>
        {
            var asset = new Asset { AssetNumber = "CAT-API-1", AssetName = "Chair", Department = "Ops", Description = "d", Status = "In Use", Location = "HQ", PurchaseCost = 100 };
            db.Assets.Add(asset);
            await db.SaveChangesAsync();
            assetId = asset.Id;
        });

        var assigned = await editor.PutAsJsonAsync($"/api/Asset/{assetId}/category", new { categoryId });
        assigned.StatusCode.Should().Be(HttpStatusCode.OK);

        var asset2 = await (await editor.GetAsync($"/api/Asset/{assetId}")).ReadAsync();
        asset2.GetProperty("data").GetProperty("categoryId").GetInt32().Should().Be(categoryId);

        (await editor.PutAsJsonAsync($"/api/Asset/{assetId}/category", new { categoryId = 999999 })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await editor.PutAsJsonAsync($"/api/Asset/{assetId}/category", new { categoryId = (int?)null })).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Pages_ListCreateEditToggle_AndPermissions()
    {
        var reader = factory.CreatePageClient("catpage.reader@lolc.com");
        (await reader.GetAsync("/AssetCategories/Create")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await reader.GetHtmlAsync("/AssetCategories")).Should().Contain("Asset Categories").And.NotContain("New Category");

        var admin = factory.CreatePageClient("catpage.admin@lolc.com", "CATEGORY_MANAGE");
        (await admin.GetHtmlAsync("/AssetCategories")).Should().Contain("New Category");

        var invalid = await admin.PostFormAsync("/AssetCategories/Create", [F("Form.Code", "bad code"), F("Form.Name", "Bad")]);
        invalid.StatusCode.Should().Be(HttpStatusCode.OK);

        var create = await admin.PostFormAsync("/AssetCategories/Create",
            [F("Form.Code", "page-furn"), F("Form.Name", "Furniture"), F("Form.Description", "Desks and chairs")]);
        create.StatusCode.Should().Be(HttpStatusCode.Redirect, await create.Content.ReadAsStringAsync());

        var duplicate = await admin.PostFormAsync("/AssetCategories/Create", [F("Form.Code", "PAGE-FURN"), F("Form.Name", "Again")]);
        duplicate.StatusCode.Should().Be(HttpStatusCode.OK);
        (await duplicate.Content.ReadAsStringAsync()).Should().Contain("already exists");

        var list = await admin.GetHtmlAsync("/AssetCategories");
        list.Should().Contain("PAGE-FURN").And.Contain("Desks and chairs").And.Contain("Deactivate");

        int id;
        using (var scope = factory.Services.CreateScope())
            id = (await scope.ServiceProvider.GetRequiredService<AssetManagement.Infrastructure.Persistence.AppDbContext>()
                .AssetCategories.SingleAsync(c => c.Code == "PAGE-FURN")).Id;

        var edit = await admin.PostFormAsync($"/AssetCategories/Edit/{id}",
            [F("Form.Id", id.ToString()), F("Form.Code", "PAGE-FURN"), F("Form.Name", "Office Furniture"), F("Form.Active", "true")],
            $"/AssetCategories/Edit/{id}");
        edit.StatusCode.Should().Be(HttpStatusCode.Redirect, await edit.Content.ReadAsStringAsync());
        (await admin.GetHtmlAsync("/AssetCategories")).Should().Contain("Office Furniture");

        (await admin.PostFormAsync($"/AssetCategories?handler=Toggle&id={id}", [], "/AssetCategories")).StatusCode.Should().Be(HttpStatusCode.Redirect);
        (await admin.GetHtmlAsync("/AssetCategories?Status=Inactive")).Should().Contain("Office Furniture").And.Contain("Activate");
        (await admin.GetHtmlAsync("/AssetCategories?Status=Active")).Should().NotContain("Office Furniture");
    }

    [Fact]
    public async Task AssetPages_ShowCategoryPicker_AndCreateKeepsTheChoice()
    {
        await factory.SeedAsync(async db =>
        {
            if (await db.AssetCategories.CountAsync(c => c.Code == "PICK") == 0)
                db.AssetCategories.Add(new AssetCategory { Code = "PICK", Name = "Pickable" });
        });
        var client = factory.CreatePageClient("asset.creator@lolc.com", "ASSET_CREATE", "ASSET_EDIT");

        var form = await client.GetHtmlAsync("/Assets/Create");
        form.Should().Contain("PICK - Pickable");

        int categoryId;
        using (var scope = factory.Services.CreateScope())
            categoryId = (await scope.ServiceProvider.GetRequiredService<AssetManagement.Infrastructure.Persistence.AppDbContext>()
                .AssetCategories.SingleAsync(c => c.Code == "PICK")).Id;

        var create = await client.PostFormAsync("/Assets/Create",
        [
            F("Asset.AssetNumber", "PICK-001"), F("Asset.AssetName", "Picked chair"), F("Asset.Department", "Ops"),
            F("Asset.Description", "d"), F("Asset.Status", "Available"), F("Asset.Location", "HQ"),
            F("Asset.PurchaseCost", "50"), F("Asset.PurchaseDate", "2026-10-01"), F("Asset.CategoryId", categoryId.ToString())
        ]);
        create.StatusCode.Should().Be(HttpStatusCode.Redirect, await create.Content.ReadAsStringAsync());

        using (var scope = factory.Services.CreateScope())
        {
            var asset = await scope.ServiceProvider.GetRequiredService<AssetManagement.Infrastructure.Persistence.AppDbContext>()
                .Assets.SingleAsync(a => a.AssetNumber == "PICK-001");
            asset.CategoryId.Should().Be(categoryId);
        }

        // The /Assets page needs the Oracle-only Dapper summary, so the category filter is checked through the API list.
        var api = await ApiClientAsync("asset.lister@lolc.com");
        var filtered = await (await api.GetAsync($"/api/Asset?searchBy=Category&search={categoryId}")).ReadAsync();
        filtered.GetProperty("data").EnumerateArray().Select(a => a.GetProperty("assetNumber").GetString()).Should().Equal("PICK-001");
    }
}
