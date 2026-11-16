using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Abstractions.Services;
using AssetManagement.Application.Common.Constants;
using AssetManagement.Application.Common.Messaging;
using AssetManagement.Application.Common.Models;
using AssetManagement.Application.Contracts;
using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Enums;
using MediatR;

namespace AssetManagement.Application.Features.Movements;

public sealed record GetMovementsPagedQuery(string? SearchBy, string? Search, string? Filter, int PageNumber, int PageSize)
    : IQuery<PaginatedResult<AssetMovement>>;

public sealed class GetMovementsPagedQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetMovementsPagedQuery, PaginatedResult<AssetMovement>>
{
    public async Task<PaginatedResult<AssetMovement>> Handle(GetMovementsPagedQuery request, CancellationToken ct)
    {
        var (searchBy, search) = MovementFilter.Resolve(request.SearchBy, request.Search, request.Filter);
        var (items, total) = await uow.Movements.GetPagedAsync(searchBy, search, request.PageNumber, request.PageSize, ct);

        return PaginatedResult<AssetMovement>.Success(items, total, request.PageNumber, request.PageSize);
    }
}

public sealed record GetMovementTypeCountsQuery(string? SearchBy, string? Search, string? Filter)
    : IQuery<Result<MovementTypeCountsViewModel>>;

public sealed class GetMovementTypeCountsQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetMovementTypeCountsQuery, Result<MovementTypeCountsViewModel>>
{
    public async Task<Result<MovementTypeCountsViewModel>> Handle(GetMovementTypeCountsQuery request, CancellationToken ct)
    {
        var (searchBy, search) = MovementFilter.Resolve(request.SearchBy, request.Search, request.Filter);
        return Result<MovementTypeCountsViewModel>.Success(await uow.Movements.CountByTypeAsync(searchBy, search, ct));
    }
}

internal static class MovementFilter
{
    public static (string? SearchBy, string? Search) Resolve(string? searchBy, string? search, string? filter) =>
        string.IsNullOrEmpty(filter) ? (searchBy, search) : ("Status", filter);
}

public sealed record GetMovementDetailsQuery(int Id) : IQuery<Result<MovementDetailsViewModel>>;

public sealed class GetMovementDetailsQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetMovementDetailsQuery, Result<MovementDetailsViewModel>>
{
    public async Task<Result<MovementDetailsViewModel>> Handle(GetMovementDetailsQuery request, CancellationToken ct)
    {
        var movement = await uow.Movements.GetWithAssetAsync(request.Id, ct);
        if (movement is null)
            return Result<MovementDetailsViewModel>.Fail(ApplicationConstants.MessageResponse.NotFound, HttpStatus.NotFound);

        RepairRecord? repair = null;
        DisposalRecord? disposal = null;

        if (movement.MovementType == MovementType.Repair)
            repair = await uow.RepairRecords.GetByMovementAsync(movement.Id, ct);
        else if (movement.MovementType == MovementType.Disposal)
            disposal = await uow.DisposalRecords.GetByMovementAsync(movement.Id, ct);

        return Result<MovementDetailsViewModel>.Success(new MovementDetailsViewModel
        {
            AssetMovement = movement,
            RepairRecord = repair,
            DisposalRecord = disposal
        }, ApplicationConstants.MessageResponse.Got);
    }
}

public sealed record GetMovementByIdQuery(int Id) : IQuery<Result<AssetMovement>>;

public sealed class GetMovementByIdQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetMovementByIdQuery, Result<AssetMovement>>
{
    public async Task<Result<AssetMovement>> Handle(GetMovementByIdQuery request, CancellationToken ct)
    {
        var movement = await uow.Movements.GetWithAssetAsync(request.Id, ct);
        return movement is null
            ? Result<AssetMovement>.Fail(ApplicationConstants.MessageResponse.NotFound, HttpStatus.NotFound)
            : Result<AssetMovement>.Success(movement, ApplicationConstants.MessageResponse.Got);
    }
}

public sealed record GetMovementForDispatchQuery(int Id) : IQuery<Result<DispatchViewModel>>;

public sealed class GetMovementForDispatchQueryHandler(IUnitOfWork uow, IQrCodeService qrCodeService)
    : IRequestHandler<GetMovementForDispatchQuery, Result<DispatchViewModel>>
{
    public async Task<Result<DispatchViewModel>> Handle(GetMovementForDispatchQuery request, CancellationToken ct)
    {
        var movement = await uow.Movements.GetWithAssetAsync(request.Id, ct);
        if (movement is null)
            return Result<DispatchViewModel>.Fail(ApplicationConstants.MessageResponse.NotFound, HttpStatus.NotFound);

        return Result<DispatchViewModel>.Success(new DispatchViewModel
        {
            Movement = movement,
            QrCodeBase64 = qrCodeService.GenerateTrackingQrCodeBase64(movement)
        }, ApplicationConstants.MessageResponse.Got);
    }
}

public sealed record GetMovementCreateContextQuery(int AssetId) : IQuery<Result<MovementCreateContextViewModel>>;

public sealed class GetMovementCreateContextQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetMovementCreateContextQuery, Result<MovementCreateContextViewModel>>
{
    public async Task<Result<MovementCreateContextViewModel>> Handle(GetMovementCreateContextQuery request, CancellationToken ct)
    {
        var assetId = request.AssetId;
        var pending = await uow.Movements.GetPendingForAssetAsync(assetId, ct);

        var isMovementPending = false;
        AssetMovement? movement = null;

        if (pending.Count != 0)
        {
            isMovementPending = true;
            var approvalRequired = pending.Where(x => x.ApprovalRequired).ToList();
            movement = approvalRequired.Count > 0
                ? approvalRequired.First()
                : pending.FirstOrDefault(x => !x.ApprovalRequired);
        }

        var isPendingApproval = false;
        var needsApproval = true;
        if (movement is not null)
        {
            isPendingApproval = movement.AwaitingApproval;
            needsApproval = movement.ApprovalRequired;
        }

        movement ??= new AssetMovement { AssetId = assetId, CurrentCustodian = "Current User" };

        var repair = movement.Id == 0
            ? new RepairRecord { AssetId = assetId }
            : await uow.RepairRecords.GetFirstByAssetAsync(assetId, ct) ?? new RepairRecord { AssetId = assetId };

        var disposal = movement.Id == 0
            ? new DisposalRecord { AssetId = assetId }
            : await uow.DisposalRecords.GetFirstByAssetAsync(assetId, ct) ?? new DisposalRecord { AssetId = assetId };

        return Result<MovementCreateContextViewModel>.Success(new MovementCreateContextViewModel
        {
            AssetMovement = movement,
            RepairRecord = repair,
            DisposalRecord = disposal,
            IsMovementPending = isMovementPending,
            IsPendingApproval = isPendingApproval,
            ApprovalRequired = needsApproval
        });
    }
}

public sealed record GetMovementByTrackingCodeQuery(string TrackingCode) : IQuery<Result<AssetMovement>>;

public sealed class GetMovementByTrackingCodeQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetMovementByTrackingCodeQuery, Result<AssetMovement>>
{
    public async Task<Result<AssetMovement>> Handle(GetMovementByTrackingCodeQuery request, CancellationToken ct)
    {
        var movement = await uow.Movements.GetDispatchedByTrackingCodeAsync(request.TrackingCode, ct);
        return movement is null
            ? Result<AssetMovement>.Fail(ApplicationConstants.MessageResponse.NotFound, HttpStatus.NotFound)
            : Result<AssetMovement>.Success(movement, ApplicationConstants.MessageResponse.Got);
    }
}

public sealed record GetRepairRecordByIdQuery(int Id) : IQuery<Result<RepairRecord>>;

public sealed class GetRepairRecordByIdQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetRepairRecordByIdQuery, Result<RepairRecord>>
{
    public async Task<Result<RepairRecord>> Handle(GetRepairRecordByIdQuery request, CancellationToken ct)
    {
        var repair = await uow.RepairRecords.FindAsync(request.Id, ct);
        return repair is null
            ? Result<RepairRecord>.Fail(ApplicationConstants.MessageResponse.NotFound, HttpStatus.NotFound)
            : Result<RepairRecord>.Success(repair, ApplicationConstants.MessageResponse.Got);
    }
}

public sealed record GetDisposalsPagedQuery(string? SearchBy, string? Search, int PageNumber, int PageSize)
    : IQuery<PaginatedResult<DisposalRecord>>;

public sealed class GetDisposalsPagedQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetDisposalsPagedQuery, PaginatedResult<DisposalRecord>>
{
    public async Task<PaginatedResult<DisposalRecord>> Handle(GetDisposalsPagedQuery request, CancellationToken ct)
    {
        var (items, total) = await uow.DisposalRecords.GetPagedAsync(
            request.SearchBy, request.Search, request.PageNumber, request.PageSize, ct);

        return PaginatedResult<DisposalRecord>.Success(items, total, request.PageNumber, request.PageSize);
    }
}

public sealed record GetDisposalCountsQuery(string? SearchBy, string? Search)
    : IQuery<Result<DisposalTypeCountsViewModel>>;

public sealed class GetDisposalCountsQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetDisposalCountsQuery, Result<DisposalTypeCountsViewModel>>
{
    public async Task<Result<DisposalTypeCountsViewModel>> Handle(GetDisposalCountsQuery request, CancellationToken ct) =>
        Result<DisposalTypeCountsViewModel>.Success(await uow.DisposalRecords.CountsAsync(request.SearchBy, request.Search, ct));
}
