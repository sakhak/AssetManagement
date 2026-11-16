using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Common.Constants;
using AssetManagement.Application.Common.Messaging;
using AssetManagement.Application.Common.Models;
using AssetManagement.Application.Contracts;
using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Enums;
using FluentValidation;
using MapsterMapper;
using MediatR;

namespace AssetManagement.Application.Features.Movements;

public sealed record CreateMovementCommand : ICommand<Result<AssetMovement>>
{
    public MovementInput Movement { get; init; } = new();
    public string MovementType { get; init; } = string.Empty;
    public bool ApprovalRequired { get; init; }
    public string ApprovedBy { get; init; } = string.Empty;
    public RepairInput? Repair { get; init; }
    public DisposalInput? Disposal { get; init; }
    public string? StaffId { get; init; }
}

public sealed class CreateMovementCommandValidator : AbstractValidator<CreateMovementCommand>
{
    public CreateMovementCommandValidator()
    {
        RuleFor(x => x.Movement.AssetId).GreaterThan(0);
        RuleFor(x => x.MovementType).NotEmpty();
    }
}

public sealed class CreateMovementCommandHandler(IUnitOfWork uow, IMapper mapper)
    : IRequestHandler<CreateMovementCommand, Result<AssetMovement>>
{
    public async Task<Result<AssetMovement>> Handle(CreateMovementCommand request, CancellationToken ct)
    {
        var movement = mapper.Map<AssetMovement>(request.Movement);
        movement.MovementType = request.MovementType;
        movement.ApprovalRequired = request.ApprovalRequired;
        movement.ApprovedBy = request.ApprovedBy;

        var created = await InitiateMovementAsync(movement, ct);

        switch (request.MovementType)
        {
            case MovementType.Repair when request.Repair is not null:
                await SaveRepairAsync(created, movement, mapper.Map<RepairRecord>(request.Repair), request.StaffId, ct);
                break;

            case MovementType.Disposal when request.Disposal is not null:
                await SaveDisposalAsync(created, movement, mapper.Map<DisposalRecord>(request.Disposal), ct);
                break;
        }

        return Result<AssetMovement>.Success(created, ApplicationConstants.MessageResponse.Created);
    }

    private async Task<AssetMovement> InitiateMovementAsync(AssetMovement movement, CancellationToken ct)
    {
        var asset = await uow.Assets.FindAsync(movement.AssetId, ct) ?? throw new Exception("Asset not found.");

        if (movement.MovementType == MovementType.Disposal && asset.CalculateBookValue() > 0)
        {
            movement.ApprovalRequired = true;
            movement.Status = MovementStatus.PendingApproval;
        }

        var existing = movement.Id != 0 ? await uow.Movements.FindAsync(movement.Id, ct) : null;
        if (existing is not null)
        {
            existing.MovementType = movement.MovementType;
            existing.ApprovalRequired = movement.ApprovalRequired;
            existing.CurrentCustodian = movement.CurrentCustodian;
            existing.NewCustodian = movement.NewCustodian;
            existing.Comments = movement.Comments;
            existing.Status = movement.Status;
        }
        else
        {
            uow.Movements.Add(movement);
        }

        await uow.SaveChangesAsync(ct);
        return movement;
    }

    private async Task SaveRepairAsync(AssetMovement created, AssetMovement movement, RepairRecord input, string? staffId, CancellationToken ct)
    {
        var existing = await uow.RepairRecords.GetByMovementAndAssetAsync(created.Id, created.AssetId, ct);

        if (existing is not null)
        {
            existing.AssetMovementId = created.Id;
            existing.AssetId = created.AssetId;
            existing.ServiceProvider = input.ServiceProvider;
            existing.RepairCost = input.RepairCost;
            existing.IssueDescription = input.IssueDescription;
            existing.UpdatedAt = DateTime.Now;
            existing.UpdatedBy = staffId;
        }
        else
        {
            input.AssetMovementId = created.Id;
            input.AssetId = movement.AssetId;
            input.StartDate = DateTime.Now;
            input.CreatedBy = staffId;
            uow.RepairRecords.Add(input);
        }

        await uow.SaveChangesAsync(ct);
    }

    private async Task SaveDisposalAsync(AssetMovement created, AssetMovement movement, DisposalRecord input, CancellationToken ct)
    {
        var existing = await uow.DisposalRecords.GetSingleByMovementAndAssetAsync(created.Id, created.AssetId, ct);

        input.BookValue = 0;

        if (existing is not null)
        {
            existing.AssetMovementId = created.Id;
            existing.AssetId = movement.AssetId;
            existing.DisposalMethod = input.DisposalMethod;
            existing.ReasonForDisposal = input.ReasonForDisposal;
        }
        else
        {
            input.AssetMovementId = created.Id;
            input.AssetId = movement.AssetId;
            uow.DisposalRecords.Add(input);
        }

        await uow.SaveChangesAsync(ct);
    }
}
