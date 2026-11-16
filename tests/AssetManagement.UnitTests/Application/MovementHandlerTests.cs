using AssetManagement.Application.Features.Movements;
using AssetManagement.Infrastructure.Persistence;
using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Enums;
using AssetManagement.UnitTests.Support;
using Mapster;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.UnitTests.Application;

public class MovementHandlerTests
{
    private static IMapper Mapper() => new Mapper(new TypeAdapterConfig());

    private static async Task<(AppDbContext Db, UnitOfWork Uow, Asset Asset)> SeedAssetAsync(
        string status = AssetStatus.InUse, decimal cost = 1000, DateTime? purchaseDate = null)
    {
        var (db, uow) = TestDb.CreateUow();
        var asset = TestDb.NewAsset(status, cost, purchaseDate);
        db.Assets.Add(asset);
        await db.SaveChangesAsync();
        return (db, uow, asset);
    }

    private static CreateMovementCommand TransferCommand(int assetId, bool approvalRequired = false) => new()
    {
        Movement = new AssetManagement.Application.Contracts.MovementInput
        {
            AssetId = assetId, SourceLocation = "HO", DestinationLocation = "Branch A", CurrentCustodian = "Alice"
        },
        MovementType = MovementType.Transfer,
        ApprovalRequired = approvalRequired,
        ApprovedBy = "system",
        StaffId = "000001"
    };

    private static async Task<AssetMovement> SeedMovementAsync(
        AppDbContext db, int assetId, string status, bool approvalRequired = false,
        DateTime? approvalDate = null, string type = MovementType.Transfer)
    {
        var movement = new AssetMovement
        {
            AssetId = assetId, MovementType = type, Status = status, SourceLocation = "HO",
            DestinationLocation = "Branch A", CurrentCustodian = "Alice",
            ApprovalRequired = approvalRequired, ApprovalDate = approvalDate
        };
        db.AssetMovements.Add(movement);
        await db.SaveChangesAsync();
        return movement;
    }

    [Fact]
    public async Task CreateTransfer_PersistsPendingMovement()
    {
        var (db, uow, asset) = await SeedAssetAsync();

        var result = await new CreateMovementCommandHandler(uow, Mapper()).Handle(TransferCommand(asset.Id), default);

        result.Succeeded.Should().BeTrue();
        var stored = await db.AssetMovements.SingleAsync();
        stored.Status.Should().Be(MovementStatus.Pending);
        stored.MovementType.Should().Be(MovementType.Transfer);
        stored.ApprovedBy.Should().Be("system");
    }

    [Fact]
    public async Task CreateRepair_AddsRepairRecordWithStartDate()
    {
        var (db, uow, asset) = await SeedAssetAsync();
        var command = TransferCommand(asset.Id) with
        {
            MovementType = MovementType.Repair,
            Repair = new AssetManagement.Application.Contracts.RepairInput { ServiceProvider = "ACME", IssueDescription = "screen", RepairCost = 50 }
        };

        var result = await new CreateMovementCommandHandler(uow, Mapper()).Handle(command, default);

        result.Succeeded.Should().BeTrue();
        var repair = await db.RepairRecords.SingleAsync();
        repair.AssetMovementId.Should().Be(result.Data.Id);
        repair.StartDate.Should().NotBeNull();
        repair.CreatedBy.Should().Be("000001");
    }

    [Fact]
    public async Task CreateDisposal_ForAssetWithBookValue_RequiresApproval()
    {
        var (db, uow, asset) = await SeedAssetAsync(cost: 1000, purchaseDate: DateTime.Now.AddYears(-1));
        var command = TransferCommand(asset.Id, approvalRequired: false) with { MovementType = MovementType.Disposal };

        var result = await new CreateMovementCommandHandler(uow, Mapper()).Handle(command, default);

        result.Succeeded.Should().BeTrue();
        var stored = await db.AssetMovements.SingleAsync();
        stored.ApprovalRequired.Should().BeTrue();
        stored.Status.Should().Be(MovementStatus.PendingApproval);
    }

    [Fact]
    public async Task CreateDisposal_FirstTime_CreatesDisposalRecord()
    {
        var (db, uow, asset) = await SeedAssetAsync(cost: 1000, purchaseDate: DateTime.Now.AddYears(-1));
        var command = TransferCommand(asset.Id) with
        {
            MovementType = MovementType.Disposal,
            Disposal = new AssetManagement.Application.Contracts.DisposalInput { DisposalMethod = "Scrap", ReasonForDisposal = "Broken" }
        };

        var result = await new CreateMovementCommandHandler(uow, Mapper()).Handle(command, default);

        result.Succeeded.Should().BeTrue();
        var disposal = await db.DisposalRecords.SingleAsync();
        disposal.AssetId.Should().Be(asset.Id);
        disposal.AssetMovementId.Should().Be(result.Data!.Id);
    }

    [Fact]
    public async Task CreateMovement_UnknownAsset_Throws()
    {
        var (_, uow) = TestDb.CreateUow();

        var act = () => new CreateMovementCommandHandler(uow, Mapper()).Handle(TransferCommand(404), default);

        await act.Should().ThrowAsync<Exception>().WithMessage("Asset not found.");
    }

    [Fact]
    public async Task Dispatch_Succeeds_ForPendingMovement_AndMarksAssetInTransit()
    {
        var (db, uow, asset) = await SeedAssetAsync();
        var movement = await SeedMovementAsync(db, asset.Id, MovementStatus.Pending);

        var result = await new DispatchMovementCommandHandler(uow).Handle(new DispatchMovementCommand(movement.Id, "go"), default);

        result.Succeeded.Should().BeTrue();
        (await db.AssetMovements.SingleAsync()).Status.Should().Be(MovementStatus.Dispatched);
        (await db.Assets.SingleAsync()).Status.Should().Be(AssetStatus.InTransit);
    }

    [Fact]
    public async Task Dispatch_Fails_WhenNotPending()
    {
        var (db, uow, asset) = await SeedAssetAsync();
        var movement = await SeedMovementAsync(db, asset.Id, MovementStatus.Dispatched);

        var result = await new DispatchMovementCommandHandler(uow).Handle(new DispatchMovementCommand(movement.Id, null), default);

        result.Succeeded.Should().BeFalse();
        result.Status.Should().Be(HttpStatus.BadRequest);
    }

    [Fact]
    public async Task Dispatch_Fails_WhenApprovalStillRequired()
    {
        var (db, uow, asset) = await SeedAssetAsync();
        var movement = await SeedMovementAsync(db, asset.Id, MovementStatus.PendingApproval, approvalRequired: true);

        var result = await new DispatchMovementCommandHandler(uow).Handle(new DispatchMovementCommand(movement.Id, null), default);

        result.Message.Should().Be("This movement requires approval before dispatch.");
    }

    [Fact]
    public async Task Dispatch_UnknownMovement_ReturnsNotFound()
    {
        var (_, uow) = TestDb.CreateUow();

        var result = await new DispatchMovementCommandHandler(uow).Handle(new DispatchMovementCommand(1, null), default);

        result.Status.Should().Be(HttpStatus.NotFound);
    }

    [Fact]
    public async Task Accept_Transfer_UpdatesAssetLocationAndStatus()
    {
        var (db, uow, asset) = await SeedAssetAsync(AssetStatus.InTransit);
        var movement = await SeedMovementAsync(db, asset.Id, MovementStatus.Dispatched);

        var result = await new AcceptMovementCommandHandler(uow)
            .Handle(new AcceptMovementCommand(movement.TrackingCode!, "Bob", "received"), default);

        result.Succeeded.Should().BeTrue();
        var stored = await db.Assets.SingleAsync();
        stored.Status.Should().Be(AssetStatus.InUse);
        stored.Location.Should().Be("Branch A");
    }

    [Fact]
    public async Task Accept_UnknownTrackingCode_ReturnsNotFound()
    {
        var (_, uow) = TestDb.CreateUow();

        var result = await new AcceptMovementCommandHandler(uow).Handle(new AcceptMovementCommand("nope", "Bob", null), default);

        result.Status.Should().Be(HttpStatus.NotFound);
    }

    [Fact]
    public async Task SendToApprove_SetsPendingApprovalStatus()
    {
        var (db, uow, asset) = await SeedAssetAsync();
        var movement = await SeedMovementAsync(db, asset.Id, MovementStatus.Pending, type: MovementType.Disposal);

        var result = await new SendToApproveCommandHandler(uow).Handle(new SendToApproveCommand(movement.Id, "A"), default);

        result.Succeeded.Should().BeTrue();
        result.Data.Status.Should().Be(ApprovalStatus.PendingApproval);
        result.Data.Authorizer.Should().Be("A");
    }

    [Fact]
    public async Task ApproveDisposal_UpdatesDisposalAndMovement()
    {
        var (db, uow, asset) = await SeedAssetAsync();
        var movement = await SeedMovementAsync(db, asset.Id, MovementStatus.PendingApproval, true, type: MovementType.Disposal);
        var disposal = new DisposalRecord { AssetId = asset.Id, AssetMovementId = movement.Id, ApprovedBy = "designated" };
        db.DisposalRecords.Add(disposal);
        await db.SaveChangesAsync();

        var result = await new ApproveDisposalCommandHandler(uow)
            .Handle(new ApproveDisposalCommand(disposal.Id, ApprovalStatus.Approved, "ok", "boss@x.com"), default);

        result.Succeeded.Should().BeTrue();
        result.Message.Should().Be("Disposal Approved successfully.");
        var storedMovement = await db.AssetMovements.SingleAsync();
        storedMovement.Status.Should().Be(ApprovalStatus.Approved);
        storedMovement.ApprovedBy.Should().Be("boss@x.com");
        storedMovement.ApprovalReason.Should().Be("ok");
    }

    [Fact]
    public async Task ApproveDisposal_AlreadyFinalized_Fails()
    {
        var (db, uow, asset) = await SeedAssetAsync();
        var movement = await SeedMovementAsync(db, asset.Id, ApprovalStatus.Approved, type: MovementType.Disposal);
        var disposal = new DisposalRecord { AssetId = asset.Id, AssetMovementId = movement.Id, Status = ApprovalStatus.Approved };
        db.DisposalRecords.Add(disposal);
        await db.SaveChangesAsync();

        var result = await new ApproveDisposalCommandHandler(uow)
            .Handle(new ApproveDisposalCommand(disposal.Id, ApprovalStatus.Rejected, "x", "boss"), default);

        result.Message.Should().Be("This disposal has already been finalized.");
    }

    [Fact]
    public async Task UpdateRepairStatus_AppendsNotes()
    {
        var (db, uow, asset) = await SeedAssetAsync();
        var movement = await SeedMovementAsync(db, asset.Id, MovementStatus.Pending, type: MovementType.Repair);
        var repair = new RepairRecord { AssetId = asset.Id, AssetMovementId = movement.Id, Notes = "old" };
        db.RepairRecords.Add(repair);
        await db.SaveChangesAsync();

        var result = await new UpdateRepairStatusCommandHandler(uow)
            .Handle(new UpdateRepairStatusCommand(repair.Id, asset.Id, "In Progress", "new", "000009"), default);

        result.Succeeded.Should().BeTrue();
        var stored = await db.RepairRecords.SingleAsync();
        stored.Notes.Should().Be("old" + Environment.NewLine + "new");
        stored.RepairStatus.Should().Be("In Progress");
        stored.UpdatedBy.Should().Be("000009");
    }

    [Fact]
    public async Task UpdateRepairStatus_Completed_ClosesMovementAndReturnsAssetToInUse()
    {
        var (db, uow, asset) = await SeedAssetAsync(AssetStatus.Maintenance);
        var movement = await SeedMovementAsync(db, asset.Id, MovementStatus.Accepted, type: MovementType.Repair);
        var repair = new RepairRecord { AssetId = asset.Id, AssetMovementId = movement.Id };
        db.RepairRecords.Add(repair);
        await db.SaveChangesAsync();

        var result = await new UpdateRepairStatusCommandHandler(uow)
            .Handle(new UpdateRepairStatusCommand(repair.Id, asset.Id, "Completed", "done", "000009"), default);

        result.Succeeded.Should().BeTrue();
        (await db.AssetMovements.SingleAsync()).Status.Should().Be(MovementStatus.Completed);
        (await db.Assets.SingleAsync()).Status.Should().Be(AssetStatus.InUse);
        (await db.RepairRecords.SingleAsync()).CompletionDate.Should().NotBeNull();
    }

    [Fact]
    public async Task UpdateRepairStatus_Completed_DoesNotOverrideDisposedAsset()
    {
        var (db, uow, asset) = await SeedAssetAsync(AssetStatus.Disposed);
        var movement = await SeedMovementAsync(db, asset.Id, MovementStatus.Accepted, type: MovementType.Repair);
        var repair = new RepairRecord { AssetId = asset.Id, AssetMovementId = movement.Id };
        db.RepairRecords.Add(repair);
        await db.SaveChangesAsync();

        await new UpdateRepairStatusCommandHandler(uow)
            .Handle(new UpdateRepairStatusCommand(repair.Id, asset.Id, "Completed", null, "000009"), default);

        (await db.Assets.SingleAsync()).Status.Should().Be(AssetStatus.Disposed);
    }

    [Fact]
    public async Task CreateContext_ReturnsExistingPendingMovement()
    {
        var (db, uow, asset) = await SeedAssetAsync();
        await SeedMovementAsync(db, asset.Id, MovementStatus.Pending, approvalRequired: true);

        var result = await new GetMovementCreateContextQueryHandler(uow).Handle(new GetMovementCreateContextQuery(asset.Id), default);

        result.Data.IsMovementPending.Should().BeTrue();
        result.Data.IsPendingApproval.Should().BeTrue();
        result.Data.AssetMovement.Id.Should().NotBe(0);
    }

    [Fact]
    public async Task CreateContext_ReturnsBlankStub_WhenNothingPending()
    {
        var (_, uow, asset) = await SeedAssetAsync();

        var result = await new GetMovementCreateContextQueryHandler(uow).Handle(new GetMovementCreateContextQuery(asset.Id), default);

        result.Data.IsMovementPending.Should().BeFalse();
        result.Data.ApprovalRequired.Should().BeTrue();
        result.Data.AssetMovement.CurrentCustodian.Should().Be("Current User");
    }
}
