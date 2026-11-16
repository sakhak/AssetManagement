using System.Net;
using AssetManagement.Domain.Entities;
using AssetManagement.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssetManagement.IntegrationTests;

public class ManagementPagesTests(ApiWebApplicationFactory factory) : IClassFixture<ApiWebApplicationFactory>
{
    private static KeyValuePair<string, string> F(string k, string v) => new(k, v);

    private async Task SeedAssetAsync(string number = "RPT-001", string department = "IT")
    {
        await factory.SeedAsync(async db =>
        {
            if (await db.Assets.CountAsync(a => a.AssetNumber == number) > 0) return;
            db.Assets.Add(new Asset
            {
                AssetNumber = number,
                AssetName = "Report laptop",
                Department = department,
                Description = "seed",
                Status = "In Use",
                Location = "Head Office",
                PurchaseCost = 1500,
                PurchaseDate = DateTime.Today.AddYears(-1)
            });
        });
    }

    [Fact]
    public async Task Dashboard_Renders_WithRealFigures()
    {
        await SeedAssetAsync("DASH-001");

        var html = await factory.CreatePageClient().GetHtmlAsync("/Dashboard");

        html.Should().Contain("Dashboard").And.Contain("Depreciated value").And.Contain("Book value").And.Contain("Needs attention");
        html.Should().NotContain("758,600", "the old mock-up numbers must be gone");
    }

    [Fact]
    public async Task Supplier_Flow_CreateEditDeactivate_AndPermissions()
    {
        var reader = factory.CreatePageClient("reader@lolc.com");
        (await reader.GetAsync("/Supplier/Create")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await reader.GetHtmlAsync("/Supplier")).Should().NotContain("New Supplier");

        var admin = factory.CreatePageClient("supplier.admin@lolc.com", "SUPPLIER_MANAGE");
        (await admin.GetHtmlAsync("/Supplier")).Should().Contain("New Supplier");

        var invalid = await admin.PostFormAsync("/Supplier/Create", [F("Form.FullName", "No Phone Ltd"), F("Form.AddressLine1", "Street 1")]);
        invalid.StatusCode.Should().Be(HttpStatusCode.OK, "validation errors re-render the form");

        var create = await admin.PostFormAsync("/Supplier/Create",
        [
            F("Form.FullName", "Dell Cambodia"), F("Form.ContactPerson", "Sok Dara"), F("Form.AddressLine1", "Phnom Penh"),
            F("Form.PhoneNumber", "012345678"), F("Form.Email", "sales@dell.example")
        ]);
        create.StatusCode.Should().Be(HttpStatusCode.Redirect, await create.Content.ReadAsStringAsync());

        var duplicate = await admin.PostFormAsync("/Supplier/Create",
        [
            F("Form.FullName", "Dell Cambodia"), F("Form.AddressLine1", "Phnom Penh"), F("Form.PhoneNumber", "012345678")
        ]);
        duplicate.StatusCode.Should().Be(HttpStatusCode.OK);
        (await duplicate.Content.ReadAsStringAsync()).Should().Contain("already exists");

        var list = await admin.GetHtmlAsync("/Supplier");
        list.Should().Contain("Dell Cambodia").And.Contain("Sok Dara").And.Contain("Deactivate");

        Guid id;
        using (var scope = factory.Services.CreateScope())
            id = (await scope.ServiceProvider.GetRequiredService<AssetManagement.Infrastructure.Persistence.AppDbContext>()
                .Supplier.SingleAsync(s => s.FullName == "Dell Cambodia")).Id;

        var edit = await admin.PostFormAsync($"/Supplier/Edit/{id}",
        [
            F("Form.Id", id.ToString()), F("Form.FullName", "Dell Cambodia Ltd"), F("Form.AddressLine1", "Phnom Penh"),
            F("Form.PhoneNumber", "012345678"), F("Form.Active", "true")
        ], $"/Supplier/Edit/{id}");
        edit.StatusCode.Should().Be(HttpStatusCode.Redirect, await edit.Content.ReadAsStringAsync());

        var toggle = await admin.PostFormAsync($"/Supplier?handler=Toggle&id={id}&active=false", [], "/Supplier");
        toggle.StatusCode.Should().Be(HttpStatusCode.Redirect);

        var filtered = await admin.GetHtmlAsync("/Supplier?Status=Inactive");
        filtered.Should().Contain("Dell Cambodia Ltd").And.Contain("Activate");
        (await admin.GetHtmlAsync("/Supplier?Status=Active")).Should().NotContain("Dell Cambodia Ltd");
    }

    [Fact]
    public async Task Reports_Hub_ListsOnlyPermittedReports()
    {
        var none = await factory.CreatePageClient("noreports@lolc.com").GetHtmlAsync("/Reports");
        var viewer = await factory.CreatePageClient("viewer@lolc.com", "REPORT_VIEW").GetHtmlAsync("/Reports");
        var depreciation = await factory.CreatePageClient("dep@lolc.com", "REPORT_DEPRECIATION").GetHtmlAsync("/Reports");

        none.Should().Contain("do not have access");
        viewer.Should().Contain("Asset Register").And.Contain("Movement Log").And.Contain("Disposal Report").And.NotContain("Depreciation Report");
        depreciation.Should().Contain("Depreciation Report").And.NotContain("Asset Register");
    }

    [Fact]
    public async Task Report_Run_Export_AndPrint()
    {
        await SeedAssetAsync("RPT-100", "Reporting");
        var client = factory.CreatePageClient("runner@lolc.com", "REPORT_VIEW", "REPORT_DEPRECIATION");

        var screen = await client.GetHtmlAsync("/Reports/Run?key=asset-register&Department=Reporting");
        screen.Should().Contain("RPT-100").And.Contain("Export Excel").And.Contain("Print / PDF");

        var dep = await client.GetHtmlAsync("/Reports/Run?key=depreciation");
        dep.Should().Contain("By Department").And.Contain("Detail");

        var print = await client.GetHtmlAsync("/Reports/Run?key=asset-register&Department=Reporting&Print=true");
        print.Should().Contain("RPT-100").And.Contain("window.print()").And.NotContain("app-sidebar");

        var export = await client.GetAsync("/Reports/Run?key=asset-register&Department=Reporting&handler=Export");
        export.StatusCode.Should().Be(HttpStatusCode.OK);
        export.Content.Headers.ContentType!.MediaType.Should().Be("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        export.Content.Headers.ContentDisposition!.FileName.Should().StartWith("asset-register-").And.EndWith(".xlsx");
        var bytes = await export.Content.ReadAsByteArrayAsync();
        bytes.Take(2).Should().Equal((byte)'P', (byte)'K');
    }

    [Fact]
    public async Task Report_Run_IsForbiddenWithoutPermission_AndNotFoundForUnknownKey()
    {
        var viewer = factory.CreatePageClient("limited@lolc.com", "REPORT_VIEW");

        (await viewer.GetAsync("/Reports/Run?key=depreciation")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await viewer.GetAsync("/Reports/Run?key=depreciation&handler=Export")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await viewer.GetAsync("/Reports/Run?key=missing")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AuditTrail_RecordsChanges_AndIsPermissionProtected()
    {
        (await factory.CreatePageClient("nobody@lolc.com").GetAsync("/Admin/AuditTrail")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var actor = factory.CreatePageClient("audited.user@lolc.com", "SUPPLIER_MANAGE", "AUDIT_VIEW");
        var create = await actor.PostFormAsync("/Supplier/Create",
        [
            F("Form.FullName", "Audit Supplier"), F("Form.AddressLine1", "Somewhere"), F("Form.PhoneNumber", "0777")
        ]);
        create.StatusCode.Should().Be(HttpStatusCode.Redirect);

        using (var scope = factory.Services.CreateScope())
        {
            var logs = await scope.ServiceProvider.GetRequiredService<AssetManagement.Infrastructure.Persistence.AppDbContext>()
                .SystemLogs.Where(l => l.Module == "Supplier" && l.Method == "POST").ToListAsync();
            logs.Should().NotBeEmpty();
            logs.Should().OnlyContain(l => l.CreatedBy == "audited.user@lolc.com");
            logs.SelectMany(l => new[] { l.RequestBody ?? "" }).Should().NotContain(b => b.Contains("__RequestVerificationToken"));
        }

        var page = await actor.GetHtmlAsync("/Admin/AuditTrail?Module=Supplier");
        page.Should().Contain("audited.user@lolc.com").And.Contain("/Supplier/Create").And.Contain("Audit Supplier");

        (await actor.GetHtmlAsync("/Admin/AuditTrail?UserName=someone.else")).Should().NotContain("audited.user@lolc.com</div>");
    }
}
