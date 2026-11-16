using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Common.Constants;
using AssetManagement.Application.Common.Messaging;
using AssetManagement.Application.Common.Models;
using AssetManagement.Application.Contracts;
using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Enums;
using AssetManagement.Domain.Rules;
using FluentValidation;
using MediatR;

namespace AssetManagement.Application.Features.Maintenance;

public sealed record GetMaintenanceRecordsPagedQuery(MaintenanceRecordFilter Filter, int PageNumber, int PageSize)
    : IQuery<PaginatedResult<MaintenanceRecordDto>>;

public sealed class GetMaintenanceRecordsPagedQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetMaintenanceRecordsPagedQuery, PaginatedResult<MaintenanceRecordDto>>
{
    public async Task<PaginatedResult<MaintenanceRecordDto>> Handle(GetMaintenanceRecordsPagedQuery request, CancellationToken ct)
    {
        var (items, total) = await uow.Maintenance.GetRecordsPagedAsync(request.Filter, request.PageNumber, request.PageSize, ct);
        return PaginatedResult<MaintenanceRecordDto>.Success(
            items.Select(MaintenanceDtoFactory.ToDto).ToList(), total, request.PageNumber, request.PageSize);
    }
}

public sealed record GetMaintenanceRecordByIdQuery(int Id) : IQuery<Result<MaintenanceRecordDto>>;

public sealed class GetMaintenanceRecordByIdQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetMaintenanceRecordByIdQuery, Result<MaintenanceRecordDto>>
{
    public async Task<Result<MaintenanceRecordDto>> Handle(GetMaintenanceRecordByIdQuery request, CancellationToken ct)
    {
        var record = await uow.Maintenance.FindRecordWithAssetAsync(request.Id, ct);
        return record is null
            ? Result<MaintenanceRecordDto>.NotFound(ApplicationConstants.MessageResponse.NotFound)
            : Result<MaintenanceRecordDto>.Success(MaintenanceDtoFactory.ToDto(record), ApplicationConstants.MessageResponse.Got);
    }
}

public sealed record PlanMaintenanceCommand(
    int AssetId,
    int? ScheduleId,
    string Type,
    string? Title,
    DateTime PlannedDate,
    string? Notes,
    bool TakesAssetOutOfService,
    Guid? SupplierId,
    string? VendorName,
    string? CreatedBy) : ICommand<Result<MaintenanceRecordDto>>;

public sealed class PlanMaintenanceCommandValidator : AbstractValidator<PlanMaintenanceCommand>
{
    public PlanMaintenanceCommandValidator()
    {
        RuleFor(x => x.AssetId).GreaterThan(0);
        RuleFor(x => x.Type).Must(t => MaintenanceType.All.Contains(t)).WithMessage("Type must be Preventive or Corrective.");
        RuleFor(x => x.Title).MaximumLength(200);
        RuleFor(x => x.Title).NotEmpty().When(x => x.ScheduleId is null).WithMessage("A title is required when the work is not from a schedule.");
        RuleFor(x => x.PlannedDate).NotEmpty();
        RuleFor(x => x.Notes).MaximumLength(2000);
        RuleFor(x => x.VendorName).MaximumLength(250);
    }
}

public sealed class PlanMaintenanceCommandHandler(IUnitOfWork uow)
    : IRequestHandler<PlanMaintenanceCommand, Result<MaintenanceRecordDto>>
{
    public async Task<Result<MaintenanceRecordDto>> Handle(PlanMaintenanceCommand request, CancellationToken ct)
    {
        var asset = await uow.Assets.GetActiveByIdAsync(request.AssetId, ct);
        if (asset is null)
            return Result<MaintenanceRecordDto>.NotFound(ApplicationConstants.MessageResponse.NotFound);

        var type = request.Type;
        var title = request.Title?.Trim();

        if (request.ScheduleId is { } scheduleId)
        {
            var schedule = await uow.Maintenance.FindScheduleAsync(scheduleId, ct);
            if (schedule is null || schedule.AssetId != asset.Id || schedule.Status != StatusCode.Active)
                return Result<MaintenanceRecordDto>.Fail("The schedule was not found for this asset or is not active.");

            if (await uow.Maintenance.FindOpenRecordForScheduleAsync(scheduleId, ct) is not null)
                return Result<MaintenanceRecordDto>.Fail("This schedule already has an open work order.");

            type = MaintenanceType.Preventive;
            title = string.IsNullOrWhiteSpace(title) ? schedule.Title : title;
        }

        var (vendorError, vendorName) = await MaintenanceWorkflow.ResolveVendorAsync(uow, request.SupplierId, request.VendorName, ct);
        if (vendorError is not null) return Result<MaintenanceRecordDto>.Fail(vendorError);

        var record = new MaintenanceRecord
        {
            AssetId = asset.Id,
            Asset = asset,
            ScheduleId = request.ScheduleId,
            Type = type,
            Title = title!,
            Status = MaintenanceStatus.Planned,
            PlannedDate = request.PlannedDate.Date,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            TakesAssetOutOfService = request.TakesAssetOutOfService,
            SupplierId = request.SupplierId,
            VendorName = vendorName,
            CreatedBy = request.CreatedBy
        };

        uow.Maintenance.Add(record);
        await uow.SaveChangesAsync(ct);

        return Result<MaintenanceRecordDto>.Success(
            MaintenanceDtoFactory.ToDto(record), ApplicationConstants.MessageResponse.Created, HttpStatus.Created);
    }
}

public sealed record StartMaintenanceCommand(int Id, string? StartedBy) : ICommand<Result<MaintenanceRecordDto>>;

public sealed class StartMaintenanceCommandHandler(IUnitOfWork uow)
    : IRequestHandler<StartMaintenanceCommand, Result<MaintenanceRecordDto>>
{
    public async Task<Result<MaintenanceRecordDto>> Handle(StartMaintenanceCommand request, CancellationToken ct)
    {
        var record = await uow.Maintenance.FindRecordWithAssetAsync(request.Id, ct);
        if (record?.Asset is null)
            return Result<MaintenanceRecordDto>.NotFound(ApplicationConstants.MessageResponse.NotFound);

        if (record.Status != MaintenanceStatus.Planned)
            return Result<MaintenanceRecordDto>.Fail($"Only a planned work order can be started; this one is {record.Status}.");

        var asset = record.Asset;
        if (record.TakesAssetOutOfService)
        {
            if (!MaintenanceRules.CanTakeOutOfService(asset.Status))
                return Result<MaintenanceRecordDto>.Fail($"The asset is currently '{asset.Status}' and cannot be taken out of service for maintenance.");

            record.PreviousAssetStatus = asset.Status;
            asset.Status = AssetStatus.Maintenance;
        }

        record.Status = MaintenanceStatus.InProgress;
        record.StartedAt = DateTime.Now;
        record.UpdatedAt = record.StartedAt;
        record.UpdatedBy = request.StartedBy;

        await uow.SaveChangesAsync(ct);
        return Result<MaintenanceRecordDto>.Success(MaintenanceDtoFactory.ToDto(record), ApplicationConstants.MessageResponse.Updated);
    }
}

public sealed record CompleteMaintenanceCommand(
    int Id,
    DateTime PerformedDate,
    string? PerformedBy,
    decimal? Cost,
    string? Currency,
    Guid? SupplierId,
    string? VendorName,
    string? Notes,
    string? CompletedBy) : ICommand<Result<MaintenanceRecordDto>>;

public sealed class CompleteMaintenanceCommandValidator : AbstractValidator<CompleteMaintenanceCommand>
{
    public CompleteMaintenanceCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.PerformedDate).NotEmpty();
        RuleFor(x => x.PerformedBy).MaximumLength(200);
        RuleFor(x => x.Cost).GreaterThanOrEqualTo(0).When(x => x.Cost.HasValue);
        RuleFor(x => x.Currency).MaximumLength(10);
        RuleFor(x => x.VendorName).MaximumLength(250);
        RuleFor(x => x.Notes).MaximumLength(2000);
    }
}

public sealed class CompleteMaintenanceCommandHandler(IUnitOfWork uow)
    : IRequestHandler<CompleteMaintenanceCommand, Result<MaintenanceRecordDto>>
{
    public async Task<Result<MaintenanceRecordDto>> Handle(CompleteMaintenanceCommand request, CancellationToken ct)
    {
        var record = await uow.Maintenance.FindRecordWithAssetAsync(request.Id, ct);
        if (record?.Asset is null)
            return Result<MaintenanceRecordDto>.NotFound(ApplicationConstants.MessageResponse.NotFound);

        if (!record.IsOpen)
            return Result<MaintenanceRecordDto>.Fail($"This work order is already {record.Status}.");

        var dateError = MaintenanceRules.ValidatePerformedDate(request.PerformedDate, DateTime.Now, record.Asset.PurchaseDate);
        if (dateError is not null) return Result<MaintenanceRecordDto>.Fail(dateError);

        var (vendorError, vendorName) = await MaintenanceWorkflow.ResolveVendorAsync(
            uow, request.SupplierId ?? record.SupplierId, request.VendorName ?? record.VendorName, ct);
        if (vendorError is not null) return Result<MaintenanceRecordDto>.Fail(vendorError);

        var schedule = record.ScheduleId is { } id ? await uow.Maintenance.FindScheduleAsync(id, ct) : null;

        record.SupplierId = request.SupplierId ?? record.SupplierId;
        record.VendorName = vendorName;
        MaintenanceWorkflow.ApplyCompletion(record, record.Asset, schedule, request.PerformedDate, request.PerformedBy,
            request.Cost, request.Currency, request.Notes, request.CompletedBy, DateTime.Now);

        await uow.SaveChangesAsync(ct);
        return Result<MaintenanceRecordDto>.Success(MaintenanceDtoFactory.ToDto(record), ApplicationConstants.MessageResponse.Updated);
    }
}

public sealed record CancelMaintenanceCommand(int Id, string? Reason, string? CancelledBy) : ICommand<Result<MaintenanceRecordDto>>;

public sealed class CancelMaintenanceCommandValidator : AbstractValidator<CancelMaintenanceCommand>
{
    public CancelMaintenanceCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Reason).MaximumLength(2000);
    }
}

public sealed class CancelMaintenanceCommandHandler(IUnitOfWork uow)
    : IRequestHandler<CancelMaintenanceCommand, Result<MaintenanceRecordDto>>
{
    public async Task<Result<MaintenanceRecordDto>> Handle(CancelMaintenanceCommand request, CancellationToken ct)
    {
        var record = await uow.Maintenance.FindRecordWithAssetAsync(request.Id, ct);
        if (record?.Asset is null)
            return Result<MaintenanceRecordDto>.NotFound(ApplicationConstants.MessageResponse.NotFound);

        if (!record.IsOpen)
            return Result<MaintenanceRecordDto>.Fail($"This work order is already {record.Status}.");

        MaintenanceWorkflow.RestoreAssetStatus(record, record.Asset);
        record.Status = MaintenanceStatus.Cancelled;
        MaintenanceWorkflow.AppendNotes(record, string.IsNullOrWhiteSpace(request.Reason) ? null : $"Cancelled: {request.Reason.Trim()}");
        record.UpdatedAt = DateTime.Now;
        record.UpdatedBy = request.CancelledBy;

        await uow.SaveChangesAsync(ct);
        return Result<MaintenanceRecordDto>.Success(MaintenanceDtoFactory.ToDto(record), ApplicationConstants.MessageResponse.Updated);
    }
}

/// <summary>
/// Logs finished work in one step (the shape a mobile app queues offline). When the schedule already has an open
/// work order, that order is completed instead of creating a second record.
/// </summary>
public sealed record RecordMaintenanceWorkCommand(
    int? AssetId,
    int? ScheduleId,
    string Type,
    string? Title,
    DateTime PerformedDate,
    string? PerformedBy,
    decimal? Cost,
    string? Currency,
    Guid? SupplierId,
    string? VendorName,
    string? Notes,
    string? RecordedBy) : ICommand<Result<MaintenanceRecordDto>>;

public sealed class RecordMaintenanceWorkCommandValidator : AbstractValidator<RecordMaintenanceWorkCommand>
{
    public RecordMaintenanceWorkCommandValidator()
    {
        RuleFor(x => x).Must(x => x.AssetId is > 0 || x.ScheduleId is > 0).WithMessage("Either an asset or a schedule is required.");
        RuleFor(x => x.Type).Must(t => MaintenanceType.All.Contains(t)).WithMessage("Type must be Preventive or Corrective.");
        RuleFor(x => x.Title).MaximumLength(200);
        RuleFor(x => x.Title).NotEmpty().When(x => x.ScheduleId is null).WithMessage("A title is required when the work is not from a schedule.");
        RuleFor(x => x.PerformedDate).NotEmpty();
        RuleFor(x => x.PerformedBy).MaximumLength(200);
        RuleFor(x => x.Cost).GreaterThanOrEqualTo(0).When(x => x.Cost.HasValue);
        RuleFor(x => x.Currency).MaximumLength(10);
        RuleFor(x => x.VendorName).MaximumLength(250);
        RuleFor(x => x.Notes).MaximumLength(2000);
    }
}

public sealed class RecordMaintenanceWorkCommandHandler(IUnitOfWork uow)
    : IRequestHandler<RecordMaintenanceWorkCommand, Result<MaintenanceRecordDto>>
{
    public async Task<Result<MaintenanceRecordDto>> Handle(RecordMaintenanceWorkCommand request, CancellationToken ct)
    {
        MaintenanceSchedule? schedule = null;
        var assetId = request.AssetId ?? 0;

        if (request.ScheduleId is { } scheduleId)
        {
            schedule = await uow.Maintenance.FindScheduleAsync(scheduleId, ct);
            if (schedule is null || schedule.Status != StatusCode.Active || (request.AssetId is > 0 && schedule.AssetId != request.AssetId))
                return Result<MaintenanceRecordDto>.Fail("The schedule was not found for this asset or is not active.");

            assetId = schedule.AssetId;

            var open = await uow.Maintenance.FindOpenRecordForScheduleAsync(scheduleId, ct);
            if (open is not null)
                return await new CompleteMaintenanceCommandHandler(uow).Handle(new CompleteMaintenanceCommand(
                    open.Id, request.PerformedDate, request.PerformedBy, request.Cost, request.Currency,
                    request.SupplierId, request.VendorName, request.Notes, request.RecordedBy), ct);
        }

        var asset = await uow.Assets.GetActiveByIdAsync(assetId, ct);
        if (asset is null)
            return Result<MaintenanceRecordDto>.NotFound(ApplicationConstants.MessageResponse.NotFound);

        var dateError = MaintenanceRules.ValidatePerformedDate(request.PerformedDate, DateTime.Now, asset.PurchaseDate);
        if (dateError is not null) return Result<MaintenanceRecordDto>.Fail(dateError);

        var (vendorError, vendorName) = await MaintenanceWorkflow.ResolveVendorAsync(uow, request.SupplierId, request.VendorName, ct);
        if (vendorError is not null) return Result<MaintenanceRecordDto>.Fail(vendorError);

        var title = string.IsNullOrWhiteSpace(request.Title) ? schedule!.Title : request.Title.Trim();
        var record = new MaintenanceRecord
        {
            AssetId = asset.Id,
            Asset = asset,
            ScheduleId = schedule?.Id,
            Type = schedule is null ? request.Type : MaintenanceType.Preventive,
            Title = title,
            PlannedDate = request.PerformedDate.Date,
            SupplierId = request.SupplierId,
            VendorName = vendorName,
            CreatedBy = request.RecordedBy
        };

        MaintenanceWorkflow.ApplyCompletion(record, asset, schedule, request.PerformedDate, request.PerformedBy,
            request.Cost, request.Currency, request.Notes, request.RecordedBy, DateTime.Now);

        uow.Maintenance.Add(record);
        await uow.SaveChangesAsync(ct);

        return Result<MaintenanceRecordDto>.Success(
            MaintenanceDtoFactory.ToDto(record), ApplicationConstants.MessageResponse.Created, HttpStatus.Created);
    }
}
