using AssetManagement.Application.Contracts.Reports;
using AssetManagement.Application.Features.Dashboard;
using AssetManagement.Application.Features.Reports;
using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Entities;
using AssetManagement.Infrastructure.Reporting;
using AssetManagement.UnitTests.Support;
using ClosedXML.Excel;

namespace AssetManagement.UnitTests.Application;

public class DashboardAndReportTests
{
    private static readonly DateTime Today = new(2026, 10, 6);

    private static Asset Asset(string number, string status = "In Use", decimal cost = 1200, string currency = "USD",
        DateTime? purchased = null, int? lifeMonths = null, DateTime? lastMaintenance = null, string department = "IT")
    {
        var a = TestDb.NewAsset(status, cost, purchased ?? Today.AddMonths(-6));
        a.AssetNumber = number;
        a.Currency = currency;
        a.Department = department;
        a.UsefulLifeMonths = lifeMonths;
        a.LastMaintenanceDate = lastMaintenance ?? Today.AddMonths(-1);
        return a;
    }

    [Fact]
    public async Task Dashboard_ComputesTotalsAlertsAndMovementCounts()
    {
        var (db, uow) = TestDb.CreateUow();
        var active = Asset("A-1");
        var fullyDepreciated = Asset("A-2", purchased: Today.AddYears(-6));
        var nearing = Asset("A-3", purchased: Today.AddMonths(-33), lifeMonths: 36);
        var overdue = Asset("A-4", lastMaintenance: Today.AddMonths(-20));
        var disposed = Asset("A-5", AssetStatus.Disposed);
        var khr = Asset("A-6", currency: "KHR", cost: 4_000_000, department: "Finance");
        db.Assets.AddRange(active, fullyDepreciated, nearing, overdue, disposed, khr);
        await db.SaveChangesAsync();

        db.MaintenanceSchedules.AddRange(
            new MaintenanceSchedule { AssetId = overdue.Id, Title = "Service", IntervalMonths = 12, NextDueDate = Today.AddDays(-5), LeadDays = 14 },
            new MaintenanceSchedule { AssetId = active.Id, Title = "Service", IntervalMonths = 12, NextDueDate = Today.AddDays(7), LeadDays = 14 },
            new MaintenanceSchedule { AssetId = nearing.Id, Title = "Service", IntervalMonths = 12, NextDueDate = Today.AddDays(90), LeadDays = 14 },
            new MaintenanceSchedule { AssetId = disposed.Id, Title = "Service", IntervalMonths = 12, NextDueDate = Today.AddDays(-30), LeadDays = 14 });

        db.AssetMovements.AddRange(
            new AssetMovement { AssetId = fullyDepreciated.Id, MovementType = MovementType.Transfer, SourceLocation = "HQ", DestinationLocation = "Branch", CurrentCustodian = "x", Status = MovementStatus.Pending },
            new AssetMovement { AssetId = nearing.Id, MovementType = MovementType.Transfer, SourceLocation = "HQ", DestinationLocation = "Branch", CurrentCustodian = "x", Status = MovementStatus.Dispatched },
            new AssetMovement { AssetId = overdue.Id, MovementType = MovementType.Repair, SourceLocation = "HQ", DestinationLocation = "Shop", CurrentCustodian = "x", Status = ApprovalStatus.PendingApproval },
            new AssetMovement { AssetId = khr.Id, MovementType = MovementType.Disposal, SourceLocation = "HQ", DestinationLocation = "Shop", CurrentCustodian = "x", Status = MovementStatus.PendingApproval });
        await db.SaveChangesAsync();

        var dto = (await new GetDashboardQueryHandler(uow).Handle(new GetDashboardQuery(Today), default)).Data;

        dto.TotalAssets.Should().Be(6);
        dto.InServiceAssets.Should().Be(5);
        dto.DisposedAssets.Should().Be(1);
        dto.FullyDepreciatedAssets.Should().Be(1);
        dto.NearingEndOfLifeAssets.Should().Be(1);
        dto.MaintenanceOverdueAssets.Should().Be(1, "only schedules of in-service assets count; the disposed asset schedule is ignored");
        dto.MaintenanceDueSoonAssets.Should().Be(1);
        dto.Totals.Select(t => t.Currency).Should().Equal("KHR", "USD");
        dto.Totals.Single(t => t.Currency == "USD").AssetCount.Should().Be(4);
        dto.Totals.Single(t => t.Currency == "USD").BookValue.Should().BeLessThan(dto.Totals.Single(t => t.Currency == "USD").Cost);
        dto.MovementsAwaitingDispatch.Should().Be(1);
        dto.MovementsInTransit.Should().Be(1);
        dto.MovementsPendingApproval.Should().Be(1);
        dto.DisposalsPendingApproval.Should().Be(1);
        dto.RecentMovements.Should().HaveCount(4);
        dto.Alerts.Select(a => a.Title).Should().Contain(["Maintenance overdue", "Maintenance due soon", "Disposals awaiting approval", "Assets in transit"]);
        dto.ByStatus.Single(s => s.Label == AssetStatus.Disposed).Count.Should().Be(1);
    }

    [Fact]
    public async Task Dashboard_WithNoData_ReturnsEmptyAlerts()
    {
        var (_, uow) = TestDb.CreateUow();

        var dto = (await new GetDashboardQueryHandler(uow).Handle(new GetDashboardQuery(Today), default)).Data;

        dto.TotalAssets.Should().Be(0);
        dto.Alerts.Should().BeEmpty();
        dto.Totals.Should().BeEmpty();
    }

    [Fact]
    public async Task UnknownReport_IsNotFound()
    {
        var (_, uow) = TestDb.CreateUow();

        var result = await new GetReportQueryHandler(uow).Handle(new GetReportQuery("nope", new ReportFilter()), default);

        result.Succeeded.Should().BeFalse();
    }

    [Fact]
    public async Task AssetRegister_FiltersAndTotalsPerCurrency()
    {
        var (db, uow) = TestDb.CreateUow();
        db.Assets.AddRange(Asset("A-1"), Asset("A-2", cost: 800), Asset("A-3", currency: "KHR", cost: 1_000_000), Asset("A-4", department: "Finance"));
        await db.SaveChangesAsync();

        var all = (await new GetReportQueryHandler(uow).Handle(new GetReportQuery(ReportCatalog.AssetRegister, new ReportFilter(AsOf: Today)), default)).Data;
        var it = (await new GetReportQueryHandler(uow).Handle(new GetReportQuery(ReportCatalog.AssetRegister, new ReportFilter(AsOf: Today, Department: "IT")), default)).Data;

        var table = all.Tables.Single();
        table.Rows.Should().HaveCount(4);
        table.Rows.Select(r => r[0]).Should().BeInAscendingOrder();
        table.TotalRows.Should().HaveCount(2);
        table.TotalRows.Single(r => (string?)r[8] == "USD")[9].Should().Be(1200m + 800m + 1200m);
        it.Tables.Single().Rows.Should().HaveCount(3);
        it.Parameters.Should().Contain(p => p.Key == "Department" && p.Value == "IT");
    }

    [Fact]
    public async Task DepreciationReport_HasTotalsGroupsAndDetail()
    {
        var (db, uow) = TestDb.CreateUow();
        db.Assets.AddRange(Asset("A-1", purchased: Today.AddYears(-1)), Asset("A-2", purchased: Today.AddYears(-10)));
        await db.SaveChangesAsync();

        var doc = (await new GetReportQueryHandler(uow).Handle(new GetReportQuery(ReportCatalog.Depreciation, new ReportFilter(AsOf: Today)), default)).Data;

        doc.Tables.Select(t => t.Name).Should().Equal("Totals", "By Department", "Detail");
        var total = doc.Tables[0].Rows.Single();
        total[1].Should().Be(2);
        ((decimal)total[3]!).Should().BeGreaterThan(1200m);
        ((decimal)total[2]! - (decimal)total[3]!).Should().Be((decimal)total[4]!);
        doc.Tables[2].Rows.Should().HaveCount(2);
        doc.Tables[2].Rows.Single(r => (string?)r[0] == "A-2")[11].Should().Be("Yes");
    }

    [Fact]
    public async Task MovementAndDisposalReports_ApplyFilters()
    {
        var (db, uow) = TestDb.CreateUow();
        var asset = Asset("A-1");
        var asset2 = Asset("A-2");
        db.Assets.AddRange(asset, asset2);
        await db.SaveChangesAsync();

        db.AssetMovements.AddRange(
            new AssetMovement { AssetId = asset.Id, MovementType = MovementType.Transfer, SourceLocation = "HQ", DestinationLocation = "B", CurrentCustodian = "x", RequestDate = new DateTime(2026, 9, 1) },
            new AssetMovement { AssetId = asset2.Id, MovementType = MovementType.Repair, SourceLocation = "HQ", DestinationLocation = "B", CurrentCustodian = "x", RequestDate = new DateTime(2026, 10, 1) });
        await db.SaveChangesAsync();
        var movement = db.AssetMovements.First();
        db.DisposalRecords.Add(new DisposalRecord { AssetId = asset.Id, AssetMovementId = movement.Id, BookValue = 100, DisposalValue = 150, DisposalDate = new DateTime(2026, 10, 2), Status = "Approved" });
        await db.SaveChangesAsync();

        var handler = new GetReportQueryHandler(uow);
        var repairs = (await handler.Handle(new GetReportQuery(ReportCatalog.Movements, new ReportFilter(Type: MovementType.Repair)), default)).Data;
        var october = (await handler.Handle(new GetReportQuery(ReportCatalog.Movements, new ReportFilter(From: new DateTime(2026, 10, 1), To: new DateTime(2026, 10, 31))), default)).Data;
        var disposals = (await handler.Handle(new GetReportQuery(ReportCatalog.Disposals, new ReportFilter(From: new DateTime(2026, 10, 1))), default)).Data;
        var none = (await handler.Handle(new GetReportQuery(ReportCatalog.Disposals, new ReportFilter(To: new DateTime(2026, 9, 30))), default)).Data;

        repairs.Tables.Single().Rows.Should().ContainSingle().Which[3].Should().Be(MovementType.Repair);
        october.Tables.Single().Rows.Should().ContainSingle();
        disposals.Tables.Single().Rows.Should().ContainSingle().Which[7].Should().Be(50m);
        none.Tables.Single().Rows.Should().BeEmpty();
    }

    [Fact]
    public void ExcelExport_WritesTitleHeadersRowsAndFormats()
    {
        var doc = new ReportDocument
        {
            Title = "Asset Register",
            GeneratedBy = "Test User",
            Parameters = [new("Department", "IT")],
            Tables =
            [
                new ReportTable
                {
                    Name = "Register",
                    Columns = [new("Asset No."), new("Cost", ReportColumnKind.Money), new("Bought", ReportColumnKind.Date), new("Qty", ReportColumnKind.Integer)],
                    Rows = [["A-1", 1234.5m, new DateTime(2026, 1, 2), 3], ["A-2", null, null, null]],
                    TotalRows = [["Total", 1234.5m]]
                },
                new ReportTable { Name = "Register", Columns = [new("Only")], Rows = [["x"]] }
            ]
        };

        var bytes = new ClosedXmlReportExporter().ToExcel(doc);

        using var workbook = new XLWorkbook(new MemoryStream(bytes));
        workbook.Worksheets.Select(w => w.Name).Should().Equal("Register", "Register (2)");
        var sheet = workbook.Worksheet(1);
        sheet.Cell(1, 1).GetString().Should().Be("Asset Register");
        sheet.Cell(2, 1).GetString().Should().Contain("Test User");
        sheet.Cell(3, 1).GetString().Should().Be("Department");
        sheet.Cell(3, 2).GetString().Should().Be("IT");
        sheet.Cell(5, 1).GetString().Should().Be("Asset No.");
        sheet.Cell(6, 2).GetDouble().Should().Be(1234.5);
        sheet.Cell(6, 2).Style.NumberFormat.Format.Should().Be("#,##0.00");
        sheet.Cell(6, 3).GetDateTime().Should().Be(new DateTime(2026, 1, 2));
        sheet.Cell(7, 2).IsEmpty().Should().BeTrue();
        sheet.Cell(8, 1).GetString().Should().Be("Total");
        sheet.Cell(8, 1).Style.Font.Bold.Should().BeTrue();
    }
}
