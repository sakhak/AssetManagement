using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AssetManagement.Domain.Entities;
using AssetManagement.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssetManagement.IntegrationTests;

public class MaintenanceTests(ApiWebApplicationFactory factory) : IClassFixture<ApiWebApplicationFactory>
{
    private static KeyValuePair<string, string> F(string k, string v) => new(k, v);

    private async Task<int> SeedAssetAsync(string number, string status = "In Use")
    {
        var id = 0;
        await factory.SeedAsync(async db =>
        {
            var existing = await db.Assets.FirstOrDefaultAsync(a => a.AssetNumber == number);
            if (existing is not null) { id = existing.Id; return; }

            var asset = new Asset
            {
                AssetNumber = number, AssetName = $"Asset {number}", Department = "IT", Description = "seed", Status = status,
                Location = "Head Office", PurchaseCost = 900, PurchaseDate = DateTime.Today.AddYears(-2)
            };
            db.Assets.Add(asset);
            await db.SaveChangesAsync();
            id = asset.Id;
        });
        return id;
    }

    private async Task<HttpClient> ApiClientAsync(string email, params string[] keys)
    {
        await factory.SeedPermissionsAsync(email, keys);
        return factory.CreateAuthenticatedClient(email);
    }

    private static HttpRequestMessage Post(string url, object? body, bool withKey = true)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(body ?? new { }) };
        if (withKey) request.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
        return request;
    }

    private static HttpRequestMessage PostWithKey(string url, object body, string key)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(body) };
        request.Headers.Add("Idempotency-Key", key);
        return request;
    }

    [Fact]
    public async Task Api_FullFlow_Schedule_Due_Record_NextDue_History()
    {
        var assetId = await SeedAssetAsync("MNT-API-1");
        var client = await ApiClientAsync("maint.api@lolc.com", "MAINT_MANAGE", "MAINT_COMPLETE");

        var created = await (await client.SendAsync(Post("/api/Maintenance/schedules", new
        {
            assetId, title = "Quarterly service", intervalMonths = 3, firstDueDate = DateTime.Today.AddDays(-4), leadDays = 14
        }))).ReadAsync();
        created.GetProperty("succeeded").GetBoolean().Should().BeTrue(created.ToString());
        var scheduleId = created.GetProperty("data").GetProperty("id").GetInt32();

        var due = await (await client.GetAsync("/api/Maintenance/due")).ReadAsync();
        var dueItem = due.GetProperty("data").EnumerateArray().Single(d => d.GetProperty("id").GetInt32() == scheduleId);
        dueItem.GetProperty("dueState").GetString().Should().Be("Overdue");
        dueItem.GetProperty("daysUntilDue").GetInt32().Should().Be(-4);

        var work = await (await client.SendAsync(Post("/api/Maintenance/work", new
        {
            scheduleId, performedDate = DateTime.Today, performedBy = "Sok", cost = 25.5m, vendorName = "Acme", notes = "cleaned"
        }))).ReadAsync();
        work.GetProperty("succeeded").GetBoolean().Should().BeTrue(work.ToString());
        work.GetProperty("data").GetProperty("status").GetString().Should().Be("Done");

        var schedule = await (await client.GetAsync($"/api/Maintenance/schedules/{scheduleId}")).ReadAsync();
        schedule.GetProperty("data").GetProperty("nextDueDate").GetDateTime().Should().Be(DateTime.Today.AddMonths(3));
        schedule.GetProperty("data").GetProperty("dueState").GetString().Should().Be("Upcoming");

        var stillDue = await (await client.GetAsync("/api/Maintenance/due")).ReadAsync();
        stillDue.GetProperty("data").EnumerateArray().Select(d => d.GetProperty("id").GetInt32()).Should().NotContain(scheduleId);

        var history = await (await client.GetAsync($"/api/Asset/{assetId}/maintenance")).ReadAsync();
        history.GetProperty("data").EnumerateArray().Should().ContainSingle().Which.GetProperty("vendorName").GetString().Should().Be("Acme");

        var asset = await (await client.GetAsync($"/api/Asset/{assetId}")).ReadAsync();
        asset.GetProperty("data").GetProperty("lastMaintenanceDate").GetDateTime().Should().Be(DateTime.Today);
    }

    [Fact]
    public async Task Api_WorkOrder_PlanStartCompleteCancel()
    {
        var assetId = await SeedAssetAsync("MNT-API-2");
        var client = await ApiClientAsync("maint.wo@lolc.com", "MAINT_MANAGE", "MAINT_COMPLETE");

        var plan = await (await client.SendAsync(Post("/api/Maintenance/records", new
        {
            assetId, type = "Corrective", title = "Replace screen", plannedDate = DateTime.Today, takesAssetOutOfService = true
        }))).ReadAsync();
        var id = plan.GetProperty("data").GetProperty("id").GetInt32();
        plan.GetProperty("data").GetProperty("status").GetString().Should().Be("Planned");

        (await (await client.SendAsync(Post($"/api/Maintenance/records/{id}/start", null))).ReadAsync())
            .GetProperty("data").GetProperty("status").GetString().Should().Be("InProgress");
        (await (await client.GetAsync($"/api/Asset/{assetId}")).ReadAsync()).GetProperty("data").GetProperty("status").GetString().Should().Be("Maintenance");

        var done = await (await client.SendAsync(Post($"/api/Maintenance/records/{id}/complete", new { performedDate = DateTime.Today, cost = 99m }))).ReadAsync();
        done.GetProperty("data").GetProperty("status").GetString().Should().Be("Done");
        (await (await client.GetAsync($"/api/Asset/{assetId}")).ReadAsync()).GetProperty("data").GetProperty("status").GetString().Should().Be("In Use");

        var second = await (await client.SendAsync(Post("/api/Maintenance/records", new { assetId, type = "Preventive", title = "Check", plannedDate = DateTime.Today }))).ReadAsync();
        var secondId = second.GetProperty("data").GetProperty("id").GetInt32();
        var cancelled = await (await client.SendAsync(Post($"/api/Maintenance/records/{secondId}/cancel", new { reason = "not needed" }))).ReadAsync();
        cancelled.GetProperty("data").GetProperty("status").GetString().Should().Be("Cancelled");

        (await client.GetAsync("/api/Maintenance/records/999999")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        var filtered = await (await client.GetAsync($"/api/Maintenance/records?assetId={assetId}&status=Done")).ReadAsync();
        filtered.GetProperty("data").EnumerateArray().Should().ContainSingle();
    }

    [Fact]
    public async Task Api_Writes_RequireAnIdempotencyKey_AndAreReplayedSafely()
    {
        var assetId = await SeedAssetAsync("MNT-API-3");
        var client = await ApiClientAsync("maint.idem@lolc.com", "MAINT_MANAGE", "MAINT_COMPLETE");

        var missing = await client.SendAsync(Post("/api/Maintenance/work", new { assetId, type = "Corrective", title = "Fix", performedDate = DateTime.Today }, withKey: false));
        missing.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await missing.ReadAsync()).GetProperty("message").GetString().Should().Contain("Idempotency-Key");

        var key = Guid.NewGuid().ToString();
        var body = new { assetId, type = "Corrective", title = "Fix once", performedDate = DateTime.Today, cost = 10m };
        var first = await client.SendAsync(PostWithKey("/api/Maintenance/work", body, key));
        var retry = await client.SendAsync(PostWithKey("/api/Maintenance/work", body, key));

        first.StatusCode.Should().Be(HttpStatusCode.OK);
        retry.Headers.GetValues("Idempotent-Replayed").Should().Equal("true");
        (await retry.ReadAsync()).GetProperty("data").GetProperty("id").GetInt32()
            .Should().Be((await first.ReadAsync()).GetProperty("data").GetProperty("id").GetInt32());

        var history = await (await client.GetAsync($"/api/Asset/{assetId}/maintenance")).ReadAsync();
        history.GetProperty("data").EnumerateArray().Count(r => r.GetProperty("title").GetString() == "Fix once").Should().Be(1);

        var other = await client.SendAsync(PostWithKey("/api/Maintenance/work", new { assetId, type = "Corrective", title = "Different", performedDate = DateTime.Today }, key));
        other.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Api_Permissions_AreEnforced()
    {
        var assetId = await SeedAssetAsync("MNT-API-4");
        var reader = await ApiClientAsync("maint.reader@lolc.com");
        var technician = await ApiClientAsync("maint.tech@lolc.com", "MAINT_COMPLETE");

        async Task<int> StatusInBody(HttpRequestMessage request) => (await (await reader.SendAsync(request)).ReadAsync()).GetProperty("status").GetInt32();

        (await StatusInBody(Post("/api/Maintenance/schedules", new { assetId, title = "x", intervalMonths = 3 }))).Should().Be(403);
        (await StatusInBody(Post("/api/Maintenance/work", new { assetId, type = "Preventive", title = "x", performedDate = DateTime.Today }))).Should().Be(403);

        (await (await reader.GetAsync("/api/Maintenance/due")).ReadAsync()).GetProperty("succeeded").GetBoolean().Should().BeTrue("reading needs no key");

        var techSchedule = await (await technician.SendAsync(Post("/api/Maintenance/schedules", new { assetId, title = "x", intervalMonths = 3 }))).ReadAsync();
        techSchedule.GetProperty("status").GetInt32().Should().Be(403, "completing work does not allow scheduling");
        var techWork = await (await technician.SendAsync(Post("/api/Maintenance/work", new { assetId, type = "Preventive", title = "ok", performedDate = DateTime.Today }))).ReadAsync();
        techWork.GetProperty("succeeded").GetBoolean().Should().BeTrue();
    }

    [Fact]
    public async Task Api_ScheduleUpdate_KeepsTheDueDateWhenOmitted_AndSyncReturnsDeactivated()
    {
        var assetId = await SeedAssetAsync("MNT-API-5");
        var client = await ApiClientAsync("maint.sync@lolc.com", "MAINT_MANAGE");
        var created = await (await client.SendAsync(Post("/api/Maintenance/schedules", new
        {
            assetId, title = "Sync me", intervalMonths = 6, firstDueDate = DateTime.Today.AddDays(40)
        }))).ReadAsync();
        var id = created.GetProperty("data").GetProperty("id").GetInt32();
        var since = Uri.EscapeDataString(DateTime.Now.AddMinutes(-1).ToString("s"));

        var put = await client.PutAsJsonAsync($"/api/Maintenance/schedules/{id}", new { assetId, title = "Sync me", intervalMonths = 6, leadDays = 7, active = false });
        put.StatusCode.Should().Be(HttpStatusCode.OK);

        var stored = await (await client.GetAsync($"/api/Maintenance/schedules/{id}")).ReadAsync();
        stored.GetProperty("data").GetProperty("nextDueDate").GetDateTime().Should().Be(DateTime.Today.AddDays(40));
        stored.GetProperty("data").GetProperty("status").GetString().Should().Be("INACTIVE");

        var activeOnly = await (await client.GetAsync($"/api/Maintenance/schedules?assetId={assetId}&activeOnly=true")).ReadAsync();
        activeOnly.GetProperty("data").EnumerateArray().Should().BeEmpty();
        var sync = await (await client.GetAsync($"/api/Maintenance/schedules?assetId={assetId}&activeOnly=true&updatedSince={since}")).ReadAsync();
        sync.GetProperty("data").EnumerateArray().Should().ContainSingle("a sync must carry deactivated schedules");
    }

    [Fact]
    public async Task Pages_DueList_Schedules_WorkOrders_FullFlow()
    {
        await SeedAssetAsync("MNT-PG-1");
        var reader = factory.CreatePageClient("mnt.page.reader@lolc.com");
        (await reader.GetHtmlAsync("/Maintenance")).Should().Contain("Maintenance Scheduler").And.NotContain("New Schedule");
        (await reader.GetAsync("/Maintenance/Schedules/Create")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await reader.GetAsync("/Maintenance/Records/Record")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var admin = factory.CreatePageClient("mnt.page.admin@lolc.com", "MAINT_MANAGE", "MAINT_COMPLETE");
        (await admin.GetHtmlAsync("/Maintenance")).Should().Contain("New Schedule").And.Contain("Record Work");

        var unknown = await admin.PostFormAsync("/Maintenance/Schedules/Create",
            [F("Form.AssetNumber", "NOPE-1"), F("Form.Title", "Service"), F("Form.IntervalMonths", "6"), F("Form.LeadDays", "14")]);
        unknown.StatusCode.Should().Be(HttpStatusCode.OK);
        (await unknown.Content.ReadAsStringAsync()).Should().Contain("No asset has that asset number");

        var create = await admin.PostFormAsync("/Maintenance/Schedules/Create",
        [
            F("Form.AssetNumber", "mnt-pg-1"), F("Form.Title", "Annual service"), F("Form.IntervalMonths", "12"),
            F("Form.NextDueDate", DateTime.Today.AddDays(-2).ToString("yyyy-MM-dd")), F("Form.LeadDays", "14")
        ]);
        create.StatusCode.Should().Be(HttpStatusCode.Redirect, await create.Content.ReadAsStringAsync());

        var due = await admin.GetHtmlAsync("/Maintenance");
        due.Should().Contain("Annual service").And.Contain("Overdue").And.Contain("2 days overdue");
        (await admin.GetHtmlAsync("/Maintenance/Schedules")).Should().Contain("Annual service").And.Contain("MNT-PG-1");

        int scheduleId;
        using (var scope = factory.Services.CreateScope())
            scheduleId = (await scope.ServiceProvider.GetRequiredService<AssetManagement.Infrastructure.Persistence.AppDbContext>()
                .MaintenanceSchedules.SingleAsync(s => s.Title == "Annual service")).Id;

        var plan = await admin.PostFormAsync($"/Maintenance/Records/Create?scheduleId={scheduleId}",
        [
            F("Form.ScheduleId", scheduleId.ToString()), F("Form.AssetNumber", "MNT-PG-1"), F("Form.Type", "Preventive"),
            F("Form.PlannedDate", DateTime.Today.ToString("yyyy-MM-dd")), F("Form.Notes", "bring spare parts"),
            F("Form.TakesAssetOutOfService", "true")
        ], $"/Maintenance/Records/Create?scheduleId={scheduleId}");
        plan.StatusCode.Should().Be(HttpStatusCode.Redirect, await plan.Content.ReadAsStringAsync());
        var detailsUrl = plan.RedirectTarget();

        var details = await admin.GetHtmlAsync(detailsUrl);
        details.Should().Contain("Annual service").And.Contain("Planned").And.Contain("Start work").And.Contain("Mark as done");

        (await admin.PostFormAsync($"{detailsUrl}?handler=Start", [], detailsUrl)).StatusCode.Should().Be(HttpStatusCode.Redirect);
        (await admin.GetHtmlAsync(detailsUrl)).Should().Contain("In progress");

        var complete = await admin.PostFormAsync($"{detailsUrl}?handler=Complete",
        [
            F("Complete.PerformedDate", DateTime.Today.ToString("yyyy-MM-dd")), F("Complete.PerformedBy", "Sok"),
            F("Complete.Cost", "35.00"), F("Complete.VendorName", "Acme Service")
        ], detailsUrl);
        complete.StatusCode.Should().Be(HttpStatusCode.Redirect, await complete.Content.ReadAsStringAsync());

        var finished = await admin.GetHtmlAsync(detailsUrl);
        finished.Should().Contain("Done").And.Contain("Acme Service").And.Contain("35.00").And.NotContain("Mark as done");
        (await admin.GetHtmlAsync("/Maintenance")).Should().NotContain("Annual service", "completing the work moves it out of the due list");
        (await admin.GetHtmlAsync("/Maintenance/Records?Status=Done")).Should().Contain("Annual service").And.Contain("MNT-PG-1");

        var record = await admin.PostFormAsync("/Maintenance/Records/Record",
        [
            F("Form.AssetNumber", "MNT-PG-1"), F("Form.Type", "Corrective"), F("Form.Title", "Replace fan"),
            F("Form.PerformedDate", DateTime.Today.ToString("yyyy-MM-dd")), F("Form.PerformedBy", "Sok")
        ]);
        record.StatusCode.Should().Be(HttpStatusCode.Redirect, await record.Content.ReadAsStringAsync());
        (await admin.GetHtmlAsync("/Maintenance/Records?Type=Corrective")).Should().Contain("Replace fan");
    }

    [Fact]
    public async Task AssetDetails_ShowsTheMaintenanceCard_AndDashboardUsesRealSchedules()
    {
        var assetId = await SeedAssetAsync("MNT-PG-2");
        string slug = "";
        await factory.SeedAsync(async db =>
        {
            var asset = await db.Assets.SingleAsync(a => a.Id == assetId);
            asset.Slug ??= "mntpg2slug";
            slug = asset.Slug;
            db.MaintenanceSchedules.Add(new MaintenanceSchedule { AssetId = assetId, Title = "Card schedule", IntervalMonths = 6, NextDueDate = DateTime.Today.AddDays(-1), LeadDays = 14 });
        });

        var viewer = factory.CreatePageClient("mnt.card@lolc.com", "ASSET_DETAIL", "MAINT_MANAGE", "MAINT_COMPLETE");
        var details = await viewer.GetHtmlAsync($"/Assets/Details/{slug}");
        details.Should().Contain("Card schedule").And.Contain("Add schedule").And.Contain("Record work").And.Contain("Overdue");

        var dashboard = await viewer.GetHtmlAsync("/Dashboard");
        dashboard.Should().Contain("Maintenance overdue");
    }

    [Fact]
    public async Task Reports_IncludeMaintenance_AndExport()
    {
        await SeedAssetAsync("MNT-RPT-1");
        var client = factory.CreatePageClient("mnt.report@lolc.com", "REPORT_VIEW");

        var hub = await client.GetHtmlAsync("/Reports");
        hub.Should().Contain("Maintenance History").And.Contain("Upcoming Maintenance");

        (await client.GetHtmlAsync("/Reports/Run?key=maintenance-history&Type=Corrective")).Should().Contain("Maintenance History");
        (await client.GetHtmlAsync("/Reports/Run?key=maintenance-upcoming")).Should().Contain("Upcoming Maintenance");
        var export = await client.GetAsync("/Reports/Run?key=maintenance-history&handler=Export");
        export.StatusCode.Should().Be(HttpStatusCode.OK);
        export.Content.Headers.ContentType!.MediaType.Should().Contain("spreadsheetml");
    }
}
