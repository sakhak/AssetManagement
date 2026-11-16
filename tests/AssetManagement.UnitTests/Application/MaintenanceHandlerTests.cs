using AssetManagement.Application.Common.Models;
using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Contracts;
using AssetManagement.Application.Contracts.Reports;
using AssetManagement.Application.Features.Maintenance;
using AssetManagement.Application.Features.Movements;
using AssetManagement.Application.Features.Reports;
using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Enums;
using AssetManagement.Infrastructure.Persistence;
using AssetManagement.UnitTests.Support;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.UnitTests.Application;

public class MaintenanceHandlerTests
{
    private static async Task<(AppDbContext Db, UnitOfWork Uow, Asset Asset)> SeedAsync(string status = AssetStatus.InUse)
    {
        var (db, uow) = TestDb.CreateUow();
        var asset = TestDb.NewAsset(status, 1000, DateTime.Today.AddYears(-2));
        asset.LastMaintenanceDate = null;
        db.Assets.Add(asset);
        await db.SaveChangesAsync();
        return (db, uow, asset);
    }

    private static Task<Result<MaintenanceScheduleDto>> CreateScheduleAsync(
        UnitOfWork uow, int assetId, string title = "Quarterly service", int months = 3, DateTime? first = null, int lead = 14) =>
        new CreateMaintenanceScheduleCommandHandler(uow)
            .Handle(new CreateMaintenanceScheduleCommand(assetId, title, months, first, lead, "admin"), default);

    private static CompleteMaintenanceCommand Complete(int id, DateTime? date = null, decimal? cost = null) =>
        new(id, date ?? DateTime.Today, "Technician", cost, null, null, "Dell Service", "all good", "tech");

    [Fact]
    public async Task CreateSchedule_DefaultsFirstDueToOneIntervalAfterLastMaintenanceOrToday()
    {
        var (db, uow, asset) = await SeedAsync();

        var fresh = await CreateScheduleAsync(uow, asset.Id, months: 6);
        asset.LastMaintenanceDate = DateTime.Today.AddMonths(-10);
        await db.SaveChangesAsync();
        var afterService = await CreateScheduleAsync(uow, asset.Id, "Annual", 12);
        var explicitDate = await CreateScheduleAsync(uow, asset.Id, "Filter", 1, new DateTime(2027, 1, 15));

        fresh.Data.NextDueDate.Should().Be(DateTime.Today.AddMonths(6));
        afterService.Data.NextDueDate.Should().Be(DateTime.Today.AddMonths(-10).AddMonths(12));
        explicitDate.Data.NextDueDate.Should().Be(new DateTime(2027, 1, 15));
        fresh.Data.AssetNumber.Should().Be(asset.AssetNumber);
    }

    [Fact]
    public async Task CreateSchedule_RejectsDuplicateTitleUnknownAssetAndBadInput()
    {
        var (_, uow, asset) = await SeedAsync();
        await CreateScheduleAsync(uow, asset.Id);

        (await CreateScheduleAsync(uow, asset.Id, "quarterly SERVICE")).Succeeded.Should().BeFalse();
        (await CreateScheduleAsync(uow, 999)).Status.Should().Be(HttpStatus.NotFound);

        var validator = new CreateMaintenanceScheduleCommandValidator();
        validator.Validate(new CreateMaintenanceScheduleCommand(asset.Id, "", 3, null, 14, null)).IsValid.Should().BeFalse();
        validator.Validate(new CreateMaintenanceScheduleCommand(asset.Id, "x", 0, null, 14, null)).IsValid.Should().BeFalse();
        validator.Validate(new CreateMaintenanceScheduleCommand(asset.Id, "x", 121, null, 14, null)).IsValid.Should().BeFalse();
        validator.Validate(new CreateMaintenanceScheduleCommand(asset.Id, "x", 12, null, 366, null)).IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task UpdateSchedule_ChangesFields_AndDeactivationHidesItFromTheDueList()
    {
        var (_, uow, asset) = await SeedAsync();
        var schedule = (await CreateScheduleAsync(uow, asset.Id, first: DateTime.Today.AddDays(-3))).Data;
        var due = new GetMaintenanceDueQueryHandler(uow);

        (await due.Handle(new GetMaintenanceDueQuery(null, null, null), default)).Data.Should().ContainSingle();

        var updated = await new UpdateMaintenanceScheduleCommandHandler(uow).Handle(
            new UpdateMaintenanceScheduleCommand(schedule.Id, "Monthly check", 1, DateTime.Today.AddDays(-3), 7, false, "editor"), default);

        updated.Succeeded.Should().BeTrue();
        updated.Data.Title.Should().Be("Monthly check");
        updated.Data.Status.Should().Be(StatusCode.Inactive);
        (await due.Handle(new GetMaintenanceDueQuery(null, null, null), default)).Data.Should().BeEmpty();
        (await new UpdateMaintenanceScheduleCommandHandler(uow).Handle(
            new UpdateMaintenanceScheduleCommand(999, "x", 1, DateTime.Today, 7, true, "e"), default)).Status.Should().Be(HttpStatus.NotFound);
    }

    [Fact]
    public async Task DueList_OrdersByUrgency_AndHonoursWithinDaysAndFilters()
    {
        var (db, uow, first) = await SeedAsync();
        var second = TestDb.NewAsset(AssetStatus.InUse, 500, DateTime.Today.AddYears(-1));
        second.AssetNumber = "A-002"; second.Department = "Finance"; second.Location = "Branch";
        var retired = TestDb.NewAsset(AssetStatus.Retired, 500, DateTime.Today.AddYears(-1));
        retired.AssetNumber = "A-003";
        db.Assets.AddRange(second, retired);
        await db.SaveChangesAsync();

        await CreateScheduleAsync(uow, first.Id, "Soon", first: DateTime.Today.AddDays(5));
        await CreateScheduleAsync(uow, second.Id, "Late", first: DateTime.Today.AddDays(-10));
        await CreateScheduleAsync(uow, first.Id, "Far", first: DateTime.Today.AddDays(200));
        await CreateScheduleAsync(uow, retired.Id, "Ignored", first: DateTime.Today.AddDays(-10));
        var handler = new GetMaintenanceDueQueryHandler(uow);

        var def = (await handler.Handle(new GetMaintenanceDueQuery(null, null, null), default)).Data;
        var wide = (await handler.Handle(new GetMaintenanceDueQuery(null, null, 365), default)).Data;
        var finance = (await handler.Handle(new GetMaintenanceDueQuery("Finance", null, null), default)).Data;

        def.Select(d => d.Title).Should().Equal("Late", "Soon");
        def[0].DueState.Should().Be(MaintenanceDueState.Overdue);
        def[0].DaysUntilDue.Should().Be(-10);
        def[1].DueState.Should().Be(MaintenanceDueState.DueSoon);
        wide.Select(d => d.Title).Should().Equal("Late", "Soon", "Far");
        finance.Should().ContainSingle().Which.Title.Should().Be("Late");
    }

    [Fact]
    public async Task RecordWork_ForASchedule_AdvancesTheScheduleAndTheAsset()
    {
        var (db, uow, asset) = await SeedAsync();
        var schedule = (await CreateScheduleAsync(uow, asset.Id, months: 3, first: DateTime.Today.AddDays(-20))).Data;
        var work = DateTime.Today.AddDays(-2);

        var result = await new RecordMaintenanceWorkCommandHandler(uow).Handle(new RecordMaintenanceWorkCommand(
            null, schedule.Id, MaintenanceType.Corrective, null, work, "Sok", 40m, "usd", null, "Dell Service", "replaced fan", "tech"), default);

        result.Succeeded.Should().BeTrue(result.Message);
        result.Data.Status.Should().Be(MaintenanceStatus.Done);
        result.Data.Type.Should().Be(MaintenanceType.Preventive, "work against a schedule is preventive");
        result.Data.Title.Should().Be("Quarterly service");
        result.Data.Currency.Should().Be("USD");
        result.Data.PerformedDate.Should().Be(work);
        (await db.MaintenanceSchedules.SingleAsync()).NextDueDate.Should().Be(work.AddMonths(3));
        (await db.Assets.SingleAsync()).LastMaintenanceDate.Should().Be(work);
        (await new GetMaintenanceDueQueryHandler(uow).Handle(new GetMaintenanceDueQuery(null, null, null), default)).Data.Should().BeEmpty();
    }

    [Fact]
    public async Task RecordWork_Adhoc_NeedsATitle_AndDoesNotMoveTheScheduleBackwards()
    {
        var (db, uow, asset) = await SeedAsync();
        var schedule = (await CreateScheduleAsync(uow, asset.Id, months: 12, first: DateTime.Today.AddMonths(6))).Data;
        var handler = new RecordMaintenanceWorkCommandHandler(uow);
        var validator = new RecordMaintenanceWorkCommandValidator();

        validator.Validate(new RecordMaintenanceWorkCommand(asset.Id, null, MaintenanceType.Corrective, "", DateTime.Today, null, null, null, null, null, null, null))
            .IsValid.Should().BeFalse();

        var adhoc = await handler.Handle(new RecordMaintenanceWorkCommand(
            asset.Id, null, MaintenanceType.Corrective, "Replace battery", DateTime.Today.AddMonths(-3), null, null, null, null, null, null, "tech"), default);
        var old = await handler.Handle(new RecordMaintenanceWorkCommand(
            asset.Id, schedule.Id, MaintenanceType.Preventive, null, DateTime.Today.AddMonths(-10), null, null, null, null, null, null, "tech"), default);

        adhoc.Succeeded.Should().BeTrue();
        adhoc.Data.ScheduleId.Should().BeNull();
        old.Succeeded.Should().BeTrue();
        (await db.MaintenanceSchedules.SingleAsync()).NextDueDate.Should().Be(DateTime.Today.AddMonths(6), "old work must not pull the due date back");
        (await db.Assets.SingleAsync()).LastMaintenanceDate.Should().Be(DateTime.Today.AddMonths(-3), "the latest work date wins");
    }

    [Fact]
    public async Task RecordWork_RejectsFutureDates_UnknownSchedulesAndInactiveSuppliers()
    {
        var (db, uow, asset) = await SeedAsync();
        var supplier = new Supplier { FullName = "Old vendor", AddressLine1 = "x", Status = BaseStatus.Inactive };
        db.Supplier.Add(supplier);
        await db.SaveChangesAsync();
        var handler = new RecordMaintenanceWorkCommandHandler(uow);
        RecordMaintenanceWorkCommand Cmd(int? assetId, int? scheduleId, DateTime date, Guid? supplierId = null) =>
            new(assetId, scheduleId, MaintenanceType.Corrective, "Fix", date, null, null, null, supplierId, null, null, "t");

        (await handler.Handle(Cmd(asset.Id, null, DateTime.Today.AddDays(3)), default)).Succeeded.Should().BeFalse();
        (await handler.Handle(Cmd(asset.Id, null, DateTime.Today.AddYears(-5)), default)).Succeeded.Should().BeFalse();
        (await handler.Handle(Cmd(asset.Id, 999, DateTime.Today), default)).Succeeded.Should().BeFalse();
        (await handler.Handle(Cmd(asset.Id, null, DateTime.Today, supplier.Id), default)).Succeeded.Should().BeFalse();
        (await handler.Handle(Cmd(999, null, DateTime.Today), default)).Status.Should().Be(HttpStatus.NotFound);
        (await db.MaintenanceRecords.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task RecordWork_WhenTheScheduleHasAnOpenWorkOrder_CompletesThatOrder()
    {
        var (db, uow, asset) = await SeedAsync();
        var schedule = (await CreateScheduleAsync(uow, asset.Id, first: DateTime.Today)).Data;
        var planned = (await new PlanMaintenanceCommandHandler(uow).Handle(new PlanMaintenanceCommand(
            asset.Id, schedule.Id, MaintenanceType.Preventive, null, DateTime.Today, null, false, null, null, "planner"), default)).Data;

        var result = await new RecordMaintenanceWorkCommandHandler(uow).Handle(new RecordMaintenanceWorkCommand(
            null, schedule.Id, MaintenanceType.Preventive, null, DateTime.Today, "Sok", null, null, null, null, null, "tech"), default);

        result.Data.Id.Should().Be(planned.Id);
        result.Data.Status.Should().Be(MaintenanceStatus.Done);
        (await db.MaintenanceRecords.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Workflow_PlanStartComplete_TakesTheAssetOutOfServiceAndRestoresIt()
    {
        var (db, uow, asset) = await SeedAsync(AssetStatus.Available);
        var plan = new PlanMaintenanceCommandHandler(uow);

        var planned = (await plan.Handle(new PlanMaintenanceCommand(
            asset.Id, null, MaintenanceType.Corrective, "Replace screen", DateTime.Today, null, true, null, "Vendor", "planner"), default)).Data;
        planned.Status.Should().Be(MaintenanceStatus.Planned);
        (await db.Assets.SingleAsync()).Status.Should().Be(AssetStatus.Available, "planning does not change the asset");

        var started = await new StartMaintenanceCommandHandler(uow).Handle(new StartMaintenanceCommand(planned.Id, "tech"), default);
        started.Data.Status.Should().Be(MaintenanceStatus.InProgress);
        (await db.Assets.SingleAsync()).Status.Should().Be(AssetStatus.Maintenance);
        (await new StartMaintenanceCommandHandler(uow).Handle(new StartMaintenanceCommand(planned.Id, "tech"), default)).Succeeded.Should().BeFalse("only planned orders start");

        var done = await new CompleteMaintenanceCommandHandler(uow).Handle(Complete(planned.Id, DateTime.Today, 120m), default);

        done.Succeeded.Should().BeTrue(done.Message);
        done.Data.Status.Should().Be(MaintenanceStatus.Done);
        done.Data.Cost.Should().Be(120m);
        done.Data.Currency.Should().Be("USD");
        done.Data.VendorName.Should().Be("Dell Service");
        (await db.Assets.SingleAsync()).Status.Should().Be(AssetStatus.Available, "the previous status is restored");
        (await new CompleteMaintenanceCommandHandler(uow).Handle(Complete(planned.Id), default)).Succeeded.Should().BeFalse("a finished order cannot be completed twice");
    }

    [Fact]
    public async Task Start_RefusesToTakeAnAssetOutOfServiceThatIsInTransit()
    {
        var (db, uow, asset) = await SeedAsync(AssetStatus.InTransit);
        var planned = (await new PlanMaintenanceCommandHandler(uow).Handle(new PlanMaintenanceCommand(
            asset.Id, null, MaintenanceType.Corrective, "Fix", DateTime.Today, null, true, null, null, "p"), default)).Data;

        var result = await new StartMaintenanceCommandHandler(uow).Handle(new StartMaintenanceCommand(planned.Id, "t"), default);

        result.Succeeded.Should().BeFalse();
        (await db.Assets.SingleAsync()).Status.Should().Be(AssetStatus.InTransit);
        (await db.MaintenanceRecords.SingleAsync()).Status.Should().Be(MaintenanceStatus.Planned);
    }

    [Fact]
    public async Task Cancel_RestoresTheAssetOfAnInProgressOrder_AndKeepsTheReason()
    {
        var (db, uow, asset) = await SeedAsync();
        var planned = (await new PlanMaintenanceCommandHandler(uow).Handle(new PlanMaintenanceCommand(
            asset.Id, null, MaintenanceType.Corrective, "Fix", DateTime.Today, "first note", true, null, null, "p"), default)).Data;
        await new StartMaintenanceCommandHandler(uow).Handle(new StartMaintenanceCommand(planned.Id, "t"), default);

        var cancelled = await new CancelMaintenanceCommandHandler(uow).Handle(new CancelMaintenanceCommand(planned.Id, "no longer needed", "boss"), default);

        cancelled.Data.Status.Should().Be(MaintenanceStatus.Cancelled);
        cancelled.Data.Notes.Should().Contain("first note").And.Contain("no longer needed");
        (await db.Assets.SingleAsync()).Status.Should().Be(AssetStatus.InUse);
        (await new CancelMaintenanceCommandHandler(uow).Handle(new CancelMaintenanceCommand(planned.Id, null, "boss"), default)).Succeeded.Should().BeFalse();
    }

    [Fact]
    public async Task Plan_OnlyOneOpenOrderPerSchedule_AndTheScheduleMustBelongToTheAsset()
    {
        var (db, uow, asset) = await SeedAsync();
        var other = TestDb.NewAsset(); other.AssetNumber = "A-9";
        db.Assets.Add(other);
        await db.SaveChangesAsync();
        var schedule = (await CreateScheduleAsync(uow, asset.Id)).Data;
        var plan = new PlanMaintenanceCommandHandler(uow);
        PlanMaintenanceCommand Cmd(int assetId) => new(assetId, schedule.Id, MaintenanceType.Corrective, null, DateTime.Today, null, false, null, null, "p");

        var first = await plan.Handle(Cmd(asset.Id), default);

        first.Succeeded.Should().BeTrue();
        first.Data.Type.Should().Be(MaintenanceType.Preventive, "a schedule order is always preventive");
        first.Data.Title.Should().Be("Quarterly service");
        (await plan.Handle(Cmd(asset.Id), default)).Succeeded.Should().BeFalse();
        (await plan.Handle(Cmd(other.Id), default)).Succeeded.Should().BeFalse();
        new PlanMaintenanceCommandValidator().Validate(new PlanMaintenanceCommand(asset.Id, null, "Weird", "x", DateTime.Today, null, false, null, null, null))
            .IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task CompletedRepair_WritesOneCorrectiveHistoryRow()
    {
        var (db, uow, asset) = await SeedAsync();
        var movement = new AssetMovement
        {
            AssetId = asset.Id, MovementType = MovementType.Repair, SourceLocation = "HQ", DestinationLocation = "Shop", CurrentCustodian = "x",
            Status = MovementStatus.Accepted
        };
        db.AssetMovements.Add(movement);
        await db.SaveChangesAsync();
        var repair = new RepairRecord
        {
            AssetId = asset.Id, AssetMovementId = movement.Id, ServiceProvider = "Dell Service", IssueDescription = "Screen broken",
            Technician = "Sok", RepairCost = 80m, CompletionDate = DateTime.Today.AddDays(-1)
        };
        db.RepairRecords.Add(repair);
        await db.SaveChangesAsync();
        var handler = new UpdateRepairStatusCommandHandler(uow);

        await handler.Handle(new UpdateRepairStatusCommand(repair.Id, asset.Id, "In Progress", null, "u"), default);
        (await db.MaintenanceRecords.CountAsync()).Should().Be(0);

        await handler.Handle(new UpdateRepairStatusCommand(repair.Id, asset.Id, "Completed", "fixed", "u"), default);
        await handler.Handle(new UpdateRepairStatusCommand(repair.Id, asset.Id, "Completed", "again", "u"), default);

        var record = await db.MaintenanceRecords.SingleAsync();
        record.Type.Should().Be(MaintenanceType.Corrective);
        record.Status.Should().Be(MaintenanceStatus.Done);
        record.Title.Should().Be("Repair: Screen broken");
        record.PerformedBy.Should().Be("Sok");
        record.VendorName.Should().Be("Dell Service");
        record.Cost.Should().Be(80m);
        record.RepairRecordId.Should().Be(repair.Id);
        (await db.Assets.SingleAsync()).LastMaintenanceDate.Should().Be(DateTime.Today.AddDays(-1));
    }

    [Fact]
    public async Task History_FiltersByAssetStatusTypeDatesAndSearch_AndSupportsSync()
    {
        var (db, uow, asset) = await SeedAsync();
        var handler = new RecordMaintenanceWorkCommandHandler(uow);
        await handler.Handle(new RecordMaintenanceWorkCommand(asset.Id, null, MaintenanceType.Preventive, "Clean", DateTime.Today.AddDays(-30), null, null, null, null, "Acme", null, "t"), default);
        await handler.Handle(new RecordMaintenanceWorkCommand(asset.Id, null, MaintenanceType.Corrective, "Fix fan", DateTime.Today.AddDays(-2), null, 15m, null, null, null, null, "t"), default);
        await new PlanMaintenanceCommandHandler(uow).Handle(new PlanMaintenanceCommand(
            asset.Id, null, MaintenanceType.Preventive, "Upcoming", DateTime.Today.AddDays(10), null, false, null, null, "p"), default);
        var query = new GetMaintenanceRecordsPagedQueryHandler(uow);
        Task<List<MaintenanceRecordDto>> Run(MaintenanceRecordFilter f) => query.Handle(new GetMaintenanceRecordsPagedQuery(f, 1, 20), default).ContinueWith(t => t.Result.Data!);

        (await Run(new MaintenanceRecordFilter(asset.Id))).Select(r => r.Title).Should().Equal("Upcoming", "Fix fan", "Clean");
        (await Run(new MaintenanceRecordFilter(Status: MaintenanceStatus.Planned))).Should().ContainSingle().Which.Title.Should().Be("Upcoming");
        (await Run(new MaintenanceRecordFilter(Type: MaintenanceType.Corrective))).Should().ContainSingle();
        (await Run(new MaintenanceRecordFilter(From: DateTime.Today.AddDays(-5), To: DateTime.Today))).Should().ContainSingle().Which.Title.Should().Be("Fix fan");
        (await Run(new MaintenanceRecordFilter(Search: "acme"))).Should().ContainSingle().Which.Title.Should().Be("Clean");
        (await Run(new MaintenanceRecordFilter(Search: asset.AssetNumber))).Should().HaveCount(3);
        (await Run(new MaintenanceRecordFilter(UpdatedSince: DateTime.Now.AddMinutes(1)))).Should().BeEmpty();
        (await Run(new MaintenanceRecordFilter(UpdatedSince: DateTime.Now.AddMinutes(-1)))).Should().HaveCount(3);
    }

    [Fact]
    public async Task MaintenanceReports_ListHistoryAndUpcoming()
    {
        var (db, uow, asset) = await SeedAsync();
        await new RecordMaintenanceWorkCommandHandler(uow).Handle(new RecordMaintenanceWorkCommand(
            asset.Id, null, MaintenanceType.Corrective, "Fix fan", DateTime.Today.AddDays(-2), "Sok", 15m, null, null, "Acme", null, "t"), default);
        await CreateScheduleAsync(uow, asset.Id, "Service", first: DateTime.Today.AddDays(-4));
        var reports = new GetReportQueryHandler(uow);

        var history = (await reports.Handle(new GetReportQuery(ReportCatalog.MaintenanceHistory, new ReportFilter(Type: MaintenanceType.Corrective)), default)).Data;
        var upcoming = (await reports.Handle(new GetReportQuery(ReportCatalog.MaintenanceUpcoming, new ReportFilter()), default)).Data;

        var row = history.Tables.Single().Rows.Should().ContainSingle().Subject;
        row[5].Should().Be("Fix fan");
        row[10].Should().Be(15m);
        history.Tables.Single().TotalRows.Single()[10].Should().Be(15m);
        history.Parameters.Should().Contain(p => p.Key == "Type" && p.Value == MaintenanceType.Corrective);

        var due = upcoming.Tables.Single().Rows.Should().ContainSingle().Subject;
        due[4].Should().Be("Service");
        due[7].Should().Be(-4);
        due[8].Should().Be(MaintenanceDueState.Overdue);
    }
}
