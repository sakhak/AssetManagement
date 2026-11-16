using System.Net;
using System.Net.Http.Json;
using AssetManagement.Domain.Entities;
using AssetManagement.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.IntegrationTests;

public class OnboardingApiTests(ApiWebApplicationFactory factory) : IClassFixture<ApiWebApplicationFactory>
{
    private static readonly string[] AllKeys =
        ["DEPRECIATION_MANAGE", "REPORT_DEPRECIATION", "PO_CREATE", "PO_APPROVE", "GRN_CREATE", "ASSET_TAG"];

    private async Task<HttpClient> ClientWithAsync(string email, params string[] keys)
    {
        await factory.SeedPermissionsAsync(email, keys);
        return factory.CreateAuthenticatedClient(email);
    }

    [Fact]
    public async Task FullFlow_Profile_Po_Approve_Grn_Tag_Depreciation()
    {
        var client = await ClientWithAsync("flow@lolc.com", AllKeys);

        var profile = await (await client.PostAsJsonAsync("/api/DepreciationProfile",
            new { code = "it_equipment", name = "IT Equipment", usefulLifeMonths = 36, salvagePercent = 0 })).ReadAsync();
        var profileId = profile.GetProperty("data").GetProperty("id").GetInt32();
        profile.GetProperty("data").GetProperty("code").GetString().Should().Be("IT_EQUIPMENT");

        await factory.SeedAsync(async db =>
        {
            if (!await db.AssetCategories.AnyAsync(c => c.Code == "IT")) db.AssetCategories.Add(new AssetManagement.Domain.Entities.AssetCategory { Code = "IT", Name = "IT Equipment" });
        });

        var created = await client.PostAsJsonAsync("/api/PurchaseOrder", new
        {
            vendorName = "Dell Technologies", currency = "USD",
            lines = new[] { new { description = "Dell Latitude 5420", categoryCode = "IT", depreciationProfileId = profileId, quantity = 10, unitCost = 1200 } }
        });
        var po = await created.ReadAsync();
        var poId = po.GetProperty("data").GetProperty("id").GetInt32();
        var lineId = po.GetProperty("data").GetProperty("lines")[0].GetProperty("id").GetInt32();
        created.StatusCode.Should().Be(HttpStatusCode.OK);
        po.GetProperty("data").GetProperty("status").GetString().Should().Be("Draft");
        po.GetProperty("data").GetProperty("totalAmount").GetDecimal().Should().Be(12000m);

        var early = await client.PostAsJsonAsync("/api/GoodsReceipt",
            new { purchaseOrderId = poId, lines = new[] { new { purchaseOrderLineId = lineId, quantityReceived = 1 } } });
        early.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var approved = await (await client.PostAsync($"/api/PurchaseOrder/{poId}/approve", null)).ReadAsync();
        approved.GetProperty("data").GetProperty("status").GetString().Should().Be("Approved");

        var grn = await (await client.PostAsJsonAsync("/api/GoodsReceipt",
            new { purchaseOrderId = poId, lines = new[] { new { purchaseOrderLineId = lineId, quantityReceived = 4 } } })).ReadAsync();
        var grnLineId = grn.GetProperty("data").GetProperty("lines")[0].GetProperty("id").GetInt32();
        grn.GetProperty("data").GetProperty("grnNumber").GetString().Should().StartWith("GRN_");

        var poAfter = await (await client.GetAsync($"/api/PurchaseOrder/{poId}")).ReadAsync();
        poAfter.GetProperty("data").GetProperty("status").GetString().Should().Be("PartiallyReceived");
        poAfter.GetProperty("data").GetProperty("lines")[0].GetProperty("receivedQuantity").GetInt32().Should().Be(4);

        var tag = await client.PostAsJsonAsync($"/api/GoodsReceipt/lines/{grnLineId}/assets", new
        {
            assets = new[]
            {
                new { assetNumber = "ASSET-001", department = "IT", location = "Phnom Penh HQ" },
                new { assetNumber = "ASSET-002", department = "IT", location = "Phnom Penh HQ" }
            }
        });
        var tagged = await tag.ReadAsync();
        tag.StatusCode.Should().Be(HttpStatusCode.OK);
        tagged.GetProperty("data").GetArrayLength().Should().Be(2);
        var assetId = tagged.GetProperty("data")[0].GetProperty("id").GetInt32();
        tagged.GetProperty("data")[0].GetProperty("purchaseCost").GetDecimal().Should().Be(1200m);
        tagged.GetProperty("data")[0].GetProperty("usefulLifeMonths").GetInt32().Should().Be(36);

        var duplicate = await client.PostAsJsonAsync($"/api/GoodsReceipt/lines/{grnLineId}/assets",
            new { assets = new[] { new { assetNumber = "ASSET-001", department = "IT", location = "HQ" } } });
        duplicate.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var depreciation = await (await client.GetAsync($"/api/Asset/{assetId}/depreciation")).ReadAsync();
        depreciation.GetProperty("data").GetProperty("annualCharge").GetDecimal().Should().Be(400m);
        depreciation.GetProperty("data").GetProperty("schedule").GetArrayLength().Should().Be(3);

        var report = await (await client.GetAsync("/api/Report/depreciation?department=IT")).ReadAsync();
        report.GetProperty("data").GetProperty("totals")[0].GetProperty("assetCount").GetInt32().Should().BeGreaterThanOrEqualTo(2);
    }

    [Fact]
    public async Task WithoutPermission_Endpoints_AreForbidden()
    {
        var client = await ClientWithAsync("nopower@lolc.com");

        var body = await (await client.PostAsJsonAsync("/api/PurchaseOrder", new { vendorName = "V", lines = Array.Empty<object>() })).ReadAsync();

        body.GetProperty("succeeded").GetBoolean().Should().BeFalse();
        body.GetProperty("status").GetInt32().Should().Be(403);
    }

    [Fact]
    public async Task Approve_RequiresApprovePermission()
    {
        var creator = await ClientWithAsync("creator@lolc.com", "PO_CREATE");
        var created = await (await creator.PostAsJsonAsync("/api/PurchaseOrder", new
        {
            vendorName = "V", lines = new[] { new { description = "x", quantity = 1, unitCost = 1 } }
        })).ReadAsync();
        var id = created.GetProperty("data").GetProperty("id").GetInt32();

        var denied = await (await creator.PostAsync($"/api/PurchaseOrder/{id}/approve", null)).ReadAsync();

        denied.GetProperty("status").GetInt32().Should().Be(403);
    }

    [Fact]
    public async Task CreatePo_WithoutLines_ReturnsValidationProblem()
    {
        var client = await ClientWithAsync("validate@lolc.com", "PO_CREATE");

        var response = await client.PostAsJsonAsync("/api/PurchaseOrder", new { vendorName = "V", lines = Array.Empty<object>() });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task Profiles_AreReadableByAnyAuthenticatedUser_ButNotWritable()
    {
        var client = await ClientWithAsync("reader@lolc.com");

        var list = await client.GetAsync("/api/DepreciationProfile");
        var write = await (await client.PostAsJsonAsync("/api/DepreciationProfile",
            new { code = "X", name = "X", usefulLifeMonths = 12 })).ReadAsync();

        (await list.ReadAsync()).GetProperty("succeeded").GetBoolean().Should().BeTrue();
        write.GetProperty("status").GetInt32().Should().Be(403);
    }

    [Fact]
    public async Task AssignProfile_ChangesAssetDepreciation()
    {
        var client = await ClientWithAsync("assign@lolc.com", "DEPRECIATION_MANAGE");
        var profile = await (await client.PostAsJsonAsync("/api/DepreciationProfile",
            new { code = "FURN", name = "Furniture", usefulLifeMonths = 120, salvagePercent = 10 })).ReadAsync();
        var profileId = profile.GetProperty("data").GetProperty("id").GetInt32();

        var asset = new Asset
        {
            AssetNumber = "FURN-1", AssetName = "Desk", Department = "Ops", Description = "d", Status = "In Use",
            Location = "HQ", Slug = "slugfurn1", PurchaseCost = 1000, PurchaseDate = DateTime.Now.AddYears(-1)
        };
        await factory.SeedAsync(db => { db.Assets.Add(asset); return Task.CompletedTask; });

        var before = await (await client.GetAsync($"/api/Asset/{asset.Id}/depreciation")).ReadAsync();
        var assigned = await (await client.PutAsJsonAsync($"/api/Asset/{asset.Id}/depreciation-profile", new { profileId })).ReadAsync();

        before.GetProperty("data").GetProperty("usesDefaultLife").GetBoolean().Should().BeTrue();
        assigned.GetProperty("data").GetProperty("usefulLifeMonths").GetInt32().Should().Be(120);
        assigned.GetProperty("data").GetProperty("salvageValue").GetDecimal().Should().Be(100m);
    }
}
