using System.Net;
using System.Text.RegularExpressions;
using AssetManagement.Domain.Entities;
using AssetManagement.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssetManagement.IntegrationTests;

public class OnboardingPagesTests(ApiWebApplicationFactory factory) : IClassFixture<ApiWebApplicationFactory>
{
    private static readonly string[] AllKeys =
        ["DEPRECIATION_MANAGE", "REPORT_DEPRECIATION", "PO_CREATE", "PO_APPROVE", "GRN_CREATE", "ASSET_TAG", "ASSET_DETAIL"];

    private static KeyValuePair<string, string> F(string k, string v) => new(k, v);

    [Theory]
    [InlineData("/Onboarding/PurchaseOrders", "Purchase Orders")]
    [InlineData("/Onboarding/GoodsReceipts", "Goods Receipts")]
    [InlineData("/Onboarding/DepreciationProfiles", "Depreciation Profiles")]
    public async Task ListPages_Render_ForAnyAuthenticatedUser(string url, string title)
    {
        var html = await factory.CreatePageClient().GetHtmlAsync(url);

        html.Should().Contain(title);
        html.Should().Contain("Purchase Orders").And.Contain("Goods Receipts").And.Contain("Depreciation Profiles");
    }

    [Fact]
    public async Task Sidebar_OnboardingLink_PointsToPurchaseOrders()
    {
        var html = await factory.CreatePageClient().GetHtmlAsync("/Onboarding/PurchaseOrders");

        html.Should().MatchRegex("href=\"/Onboarding/PurchaseOrders\"[^>]*>\\s*Asset Onboarding");
    }

    [Fact]
    public async Task CreatePages_AreForbidden_WithoutPermission()
    {
        var client = factory.CreatePageClient();

        (await client.GetAsync("/Onboarding/PurchaseOrders/Create")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await client.GetAsync("/Onboarding/DepreciationProfiles/Create")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task NewPurchaseOrderButton_IsOnlyShownWithPermission()
    {
        var without = await factory.CreatePageClient().GetHtmlAsync("/Onboarding/PurchaseOrders");
        var with = await factory.CreatePageClient("creator.page@lolc.com", "PO_CREATE").GetHtmlAsync("/Onboarding/PurchaseOrders");

        without.Should().NotContain("New Purchase Order");
        with.Should().Contain("New Purchase Order");
    }

    [Fact]
    public async Task FullFlow_ThroughPages()
    {
        var client = factory.CreatePageClient("flow.page@lolc.com", AllKeys);

        var profile = await client.PostFormAsync("/Onboarding/DepreciationProfiles/Create",
        [
            F("Form.Code", "IT_PAGE"), F("Form.Name", "IT via page"), F("Form.UsefulLifeMonths", "36"),
            F("Form.SalvagePercent", "0"), F("Form.Active", "true")
        ]);
        profile.StatusCode.Should().Be(HttpStatusCode.Redirect);
        (await client.GetHtmlAsync("/Onboarding/DepreciationProfiles")).Should().Contain("IT_PAGE").And.Contain("36 months");

        int profileId;
        using (var scope = factory.Services.CreateScope())
            profileId = (await scope.ServiceProvider.GetRequiredService<AssetManagement.Infrastructure.Persistence.AppDbContext>()
                .DepreciationProfiles.SingleAsync(p => p.Code == "IT_PAGE")).Id;

        await factory.SeedAsync(async db =>
        {
            if (await db.AssetCategories.CountAsync(c => c.Code == "IT") == 0) db.AssetCategories.Add(new AssetCategory { Code = "IT", Name = "IT Equipment" });
        });

        var create = await client.PostFormAsync("/Onboarding/PurchaseOrders/Create",
        [
            F("Form.VendorName", "Dell Technologies"), F("Form.OrderDate", "2026-10-01"), F("Form.Currency", "USD"),
            F("Form.Lines[0].Description", "Latitude 5420"), F("Form.Lines[0].CategoryCode", "IT"),
            F("Form.Lines[0].DepreciationProfileId", profileId.ToString()),
            F("Form.Lines[0].Quantity", "3"), F("Form.Lines[0].UnitCost", "1200")
        ]);
        create.StatusCode.Should().Be(HttpStatusCode.Redirect, await create.Content.ReadAsStringAsync());
        var detailsUrl = create.RedirectTarget();
        detailsUrl.Should().MatchRegex(@"/Onboarding/PurchaseOrders/Details/\d+|/Onboarding/PurchaseOrders/\d+");

        var details = await client.GetHtmlAsync(detailsUrl);
        details.Should().Contain("PO_").And.Contain("Dell Technologies").And.Contain("3,600.00").And.Contain("Approve Order");

        var approve = await client.PostFormAsync($"{detailsUrl}?handler=Approve", [], detailsUrl);
        approve.StatusCode.Should().Be(HttpStatusCode.Redirect);
        (await client.GetHtmlAsync(detailsUrl)).Should().Contain("Approved").And.Contain("Receive Goods");

        var poId = int.Parse(Regex.Match(detailsUrl, @"(\d+)$").Groups[1].Value);
        int poLineId;
        using (var scope = factory.Services.CreateScope())
            poLineId = (await scope.ServiceProvider.GetRequiredService<AssetManagement.Infrastructure.Persistence.AppDbContext>()
                .PurchaseOrderLines.SingleAsync(l => l.PurchaseOrderId == poId)).Id;

        var receiveUrl = $"/Onboarding/GoodsReceipts/Create?poId={poId}";
        (await client.GetHtmlAsync(receiveUrl)).Should().Contain("Latitude 5420").And.Contain("Receive Now");

        var tooMany = await client.PostFormAsync(receiveUrl,
            [F("Form.ReceivedDate", "2026-10-02"), F("Form.Lines[0].PurchaseOrderLineId", poLineId.ToString()), F("Form.Lines[0].QuantityReceived", "9")]);
        tooMany.StatusCode.Should().Be(HttpStatusCode.OK);
        (await tooMany.Content.ReadAsStringAsync()).Should().Contain("only 3 unit(s) remaining");

        var receive = await client.PostFormAsync(receiveUrl,
            [F("Form.ReceivedDate", "2026-10-02"), F("Form.ReceivedBy", "storekeeper"),
             F("Form.Lines[0].PurchaseOrderLineId", poLineId.ToString()), F("Form.Lines[0].QuantityReceived", "2")]);
        receive.StatusCode.Should().Be(HttpStatusCode.Redirect, await receive.Content.ReadAsStringAsync());
        var grnUrl = receive.RedirectTarget();

        var grn = await client.GetHtmlAsync(grnUrl);
        grn.Should().Contain("GRN_").And.Contain("Tag assets");

        var tagUrl = Regex.Match(grn, "href=\"(/Onboarding/GoodsReceipts/Tag/\\d+/\\d+)\"").Groups[1].Value;
        tagUrl.Should().NotBeNullOrEmpty();
        (await client.GetHtmlAsync(tagUrl)).Should().Contain("Create Assets").And.Contain("IT via page");

        var tag = await client.PostFormAsync(tagUrl,
        [
            F("Form.DepreciationProfileId", profileId.ToString()), F("Form.StartDate", "2026-10-02"),
            F("Form.Assets[0].AssetNumber", "PG-001"), F("Form.Assets[0].Department", "IT"), F("Form.Assets[0].Location", "HQ"), F("Form.Assets[0].Status", "Available"),
            F("Form.Assets[1].AssetNumber", "PG-002"), F("Form.Assets[1].Department", "IT"), F("Form.Assets[1].Location", "HQ"), F("Form.Assets[1].Status", "Available"),
            F("Form.Assets[2].AssetNumber", ""), F("Form.Assets[2].Department", ""), F("Form.Assets[2].Location", ""), F("Form.Assets[2].Status", "Available")
        ]);
        tag.StatusCode.Should().Be(HttpStatusCode.Redirect, await tag.Content.ReadAsStringAsync());
        (await client.GetHtmlAsync(grnUrl)).Should().Contain("All tagged");

        string slug;
        using (var scope = factory.Services.CreateScope())
            slug = (await scope.ServiceProvider.GetRequiredService<AssetManagement.Infrastructure.Persistence.AppDbContext>()
                .Assets.SingleAsync(a => a.AssetNumber == "PG-001")).Slug!;

        var assetPage = await client.GetHtmlAsync($"/Assets/Details/{slug}");
        assetPage.Should().Contain("Depreciation").And.Contain("IT_PAGE").And.Contain("36 months").And.Contain("Assign depreciation profile");
    }

    [Fact]
    public async Task CreatePo_WithoutLines_ShowsValidationMessage_AndKeepsFormValues()
    {
        var client = factory.CreatePageClient("invalid.page@lolc.com", "PO_CREATE");

        var response = await client.PostFormAsync("/Onboarding/PurchaseOrders/Create",
            [F("Form.VendorName", "Some Vendor"), F("Form.Currency", "USD"), F("Form.Lines[0].Description", ""), F("Form.Lines[0].Quantity", "0"), F("Form.Lines[0].UnitCost", "0")]);
        var html = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        html.Should().Contain("alert-danger-modern");
        html.Should().Contain("Some Vendor");
    }

    [Fact]
    public async Task ApproveHandler_RequiresApprovePermission()
    {
        var creator = factory.CreatePageClient("creator2.page@lolc.com", "PO_CREATE");
        var create = await creator.PostFormAsync("/Onboarding/PurchaseOrders/Create",
            [F("Form.VendorName", "V"), F("Form.Currency", "USD"), F("Form.Lines[0].Description", "x"), F("Form.Lines[0].Quantity", "1"), F("Form.Lines[0].UnitCost", "1")]);
        var detailsUrl = create.RedirectTarget();

        var denied = await creator.PostFormAsync($"{detailsUrl}?handler=Approve", [], detailsUrl);

        denied.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
