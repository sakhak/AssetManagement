using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Common.Constants;
using AssetManagement.Application.Common.Messaging;
using AssetManagement.Application.Common.Models;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Enums;
using FluentValidation;
using MediatR;
using Constants = AssetManagement.Domain.Constants;

namespace AssetManagement.Application.Features.Movements;

public sealed record SendToApproveCommand(int Id, string? Authorizer) : ICommand<Result<AssetMovement>>;

public sealed class SendToApproveCommandHandler(IUnitOfWork uow)
    : IRequestHandler<SendToApproveCommand, Result<AssetMovement>>
{
    public async Task<Result<AssetMovement>> Handle(SendToApproveCommand request, CancellationToken ct)
    {
        var movement = await uow.Movements.FindAsync(request.Id, ct);
        if (movement is null)
            return Result<AssetMovement>.Fail("Disposal movement record not found.", HttpStatus.NotFound);

        movement.SendToApprove(request.Authorizer);
        await uow.SaveChangesAsync(ct);

        return Result<AssetMovement>.Success(movement, "Send to approve successfully.");
    }
}

public sealed record DispatchMovementCommand(int MovementId, string? Comments) : ICommand<Result<AssetMovement>>;

public sealed class DispatchMovementCommandHandler(IUnitOfWork uow)
    : IRequestHandler<DispatchMovementCommand, Result<AssetMovement>>
{
    public async Task<Result<AssetMovement>> Handle(DispatchMovementCommand request, CancellationToken ct)
    {
        var movement = await uow.Movements.GetWithAssetAsync(request.MovementId, ct);
        if (movement is null)
            return Result<AssetMovement>.Fail("Movement record not found.", HttpStatus.NotFound);

        if (!movement.CanBeDispatched)
            return Result<AssetMovement>.Fail("Asset can only be dispatched when in Pending status.", HttpStatus.BadRequest);

        if (movement.AwaitingApproval)
            return Result<AssetMovement>.Fail("This movement requires approval before dispatch.", HttpStatus.BadRequest);

        movement.Dispatch(request.Comments);
        await uow.SaveChangesAsync(ct);

        return Result<AssetMovement>.Success(movement, ApplicationConstants.MessageResponse.Updated);
    }
}

public sealed record AcceptMovementCommand(string TrackingCode, string AcceptedBy, string? Comments)
    : ICommand<Result<AssetMovement>>;

public sealed class AcceptMovementCommandValidator : AbstractValidator<AcceptMovementCommand>
{
    public AcceptMovementCommandValidator()
    {
        RuleFor(x => x.TrackingCode).NotEmpty();
        RuleFor(x => x.AcceptedBy).NotEmpty();
    }
}

public sealed class AcceptMovementCommandHandler(IUnitOfWork uow)
    : IRequestHandler<AcceptMovementCommand, Result<AssetMovement>>
{
    public async Task<Result<AssetMovement>> Handle(AcceptMovementCommand request, CancellationToken ct)
    {
        var movement = await uow.Movements.GetDispatchedByTrackingCodeAsync(request.TrackingCode, ct);
        if (movement is null)
            return Result<AssetMovement>.Fail("No dispatched asset found with the provided tracking code.", HttpStatus.NotFound);

        movement.Accept(request.AcceptedBy, request.Comments);
        await uow.SaveChangesAsync(ct);

        return Result<AssetMovement>.Success(movement, ApplicationConstants.MessageResponse.Updated);
    }
}

public sealed record UpdateRepairStatusCommand(int RepairId, int AssetId, string? Status, string? Notes, string? UpdatedBy)
    : ICommand<Result>;

public sealed class UpdateRepairStatusCommandHandler(IUnitOfWork uow)
    : IRequestHandler<UpdateRepairStatusCommand, Result>
{
    private const string RepairCompleted = "Completed";

    /// <summary>A finished repair is part of the asset maintenance history (type Corrective), written once per repair.</summary>
    private async Task WriteCorrectiveHistoryAsync(RepairRecord repair, string? by, CancellationToken ct)
    {
        if (await uow.Maintenance.RecordExistsForRepairAsync(repair.Id, ct)) return;

        var asset = await uow.Assets.FindAsync(repair.AssetId, ct);
        if (asset is null) return;

        var issue = string.IsNullOrWhiteSpace(repair.IssueDescription) ? "repair" : repair.IssueDescription.Trim();
        var performed = (repair.CompletionDate ?? DateTime.Now).Date;
        var record = new MaintenanceRecord
        {
            AssetId = asset.Id,
            RepairRecordId = repair.Id,
            Type = Constants.MaintenanceType.Corrective,
            Title = $"Repair: {(issue.Length > 180 ? issue[..180] : issue)}",
            PlannedDate = (repair.StartDate ?? performed).Date,
            VendorName = repair.ServiceProvider,
            CreatedBy = by
        };

        Maintenance.MaintenanceWorkflow.ApplyCompletion(
            record, asset, null, performed, repair.Technician, repair.RepairCost, asset.Currency,
            repair.Notes is { Length: > 2000 } notes ? notes[..2000] : repair.Notes, by, DateTime.Now);

        uow.Maintenance.Add(record);
    }

    private async Task CloseMovementAsync(RepairRecord repair, CancellationToken ct)
    {
        var movement = await uow.Movements.FindAsync(repair.AssetMovementId, ct);
        if (movement is not null) movement.Status = Constants.MovementStatus.Completed;

        var asset = await uow.Assets.FindAsync(repair.AssetId, ct);
        if (asset is not null && asset.Status is Constants.AssetStatus.Maintenance or Constants.AssetStatus.UnderRepair)
            asset.Status = Constants.AssetStatus.InUse;
    }

    public async Task<Result> Handle(UpdateRepairStatusCommand request, CancellationToken ct)
    {
        var repair = await uow.RepairRecords.GetByIdAndAssetAsync(request.RepairId, request.AssetId, ct);
        if (repair is null)
            return Result.Fail(ApplicationConstants.MessageResponse.NotFound, HttpStatus.NotFound);

        repair.Notes = string.IsNullOrEmpty(repair.Notes)
            ? request.Notes
            : repair.Notes + Environment.NewLine + request.Notes;
        repair.UpdatedAt = DateTime.Now;
        repair.UpdatedBy = request.UpdatedBy;

        var justCompleted = request.Status == RepairCompleted && repair.RepairStatus != RepairCompleted;
        repair.RepairStatus = request.Status;

        if (justCompleted)
        {
            repair.CompletionDate ??= DateTime.Now;
            await CloseMovementAsync(repair, ct);
            await WriteCorrectiveHistoryAsync(repair, request.UpdatedBy, ct);
        }

        await uow.SaveChangesAsync(ct);
        return Result.Success(ApplicationConstants.MessageResponse.Updated);
    }
}

public sealed record ApproveDisposalCommand(int Id, string Approved, string? Reason, string? ApprovedByUser)
    : ICommand<Result<DisposalRecord>>;

public sealed class ApproveDisposalCommandHandler(IUnitOfWork uow)
    : IRequestHandler<ApproveDisposalCommand, Result<DisposalRecord>>
{
    public async Task<Result<DisposalRecord>> Handle(ApproveDisposalCommand request, CancellationToken ct)
    {
        var disposal = await uow.DisposalRecords.FindAsync(request.Id, ct);
        if (disposal is null)
            return Result<DisposalRecord>.Fail("Disposal record not found.", HttpStatus.NotFound);

        if (disposal.Status is Constants.ApprovalStatus.Approved or Constants.ApprovalStatus.Rejected)
            return Result<DisposalRecord>.Fail("This disposal has already been finalized.", HttpStatus.NotFound);

        disposal.Status = request.Approved;
        disposal.ApprovalDate = DateTime.Now;
        disposal.ApprovedBy = request.ApprovedByUser;

        var movement = await uow.Movements.FindAsync(disposal.AssetMovementId, ct);
        if (movement is null)
            return Result<DisposalRecord>.Fail("Disposal movement record not found.", HttpStatus.NotFound);

        movement.ApplyDisposalDecision(disposal, request.Reason);
        await uow.SaveChangesAsync(ct);

        return Result<DisposalRecord>.Success(disposal, string.Concat("Disposal ", request.Approved, " successfully."));
    }
}
