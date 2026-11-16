using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Common.Constants;
using AssetManagement.Application.Common.Messaging;
using AssetManagement.Application.Common.Models;
using AssetManagement.Application.Contracts;
using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Enums;
using FluentValidation;
using MediatR;

namespace AssetManagement.Application.Features.Maintenance;

public sealed record GetMaintenanceSchedulesQuery(int? AssetId, bool ActiveOnly = false, DateTime? UpdatedSince = null)
    : IQuery<Result<List<MaintenanceScheduleDto>>>;

public sealed class GetMaintenanceSchedulesQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetMaintenanceSchedulesQuery, Result<List<MaintenanceScheduleDto>>>
{
    public async Task<Result<List<MaintenanceScheduleDto>>> Handle(GetMaintenanceSchedulesQuery request, CancellationToken ct)
    {
        // A sync request must also receive deactivated schedules so the client can drop them.
        var activeOnly = request.ActiveOnly && request.UpdatedSince is null;
        var schedules = await uow.Maintenance.GetSchedulesAsync(request.AssetId, activeOnly, request.UpdatedSince, ct);
        var today = DateTime.Today;

        return Result<List<MaintenanceScheduleDto>>.Success(
            schedules.Select(s => MaintenanceDtoFactory.ToDto(s, today)).ToList(), ApplicationConstants.MessageResponse.Got);
    }
}

public sealed record GetMaintenanceScheduleByIdQuery(int Id) : IQuery<Result<MaintenanceScheduleDto>>;

public sealed class GetMaintenanceScheduleByIdQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetMaintenanceScheduleByIdQuery, Result<MaintenanceScheduleDto>>
{
    public async Task<Result<MaintenanceScheduleDto>> Handle(GetMaintenanceScheduleByIdQuery request, CancellationToken ct)
    {
        var schedule = await uow.Maintenance.FindScheduleWithAssetAsync(request.Id, ct);
        return schedule is null
            ? Result<MaintenanceScheduleDto>.NotFound(ApplicationConstants.MessageResponse.NotFound)
            : Result<MaintenanceScheduleDto>.Success(MaintenanceDtoFactory.ToDto(schedule, DateTime.Today), ApplicationConstants.MessageResponse.Got);
    }
}

/// <summary>Active schedules that are overdue or inside their lead window (or due within <paramref name="WithinDays"/>).</summary>
public sealed record GetMaintenanceDueQuery(string? Department, string? Location, int? WithinDays, DateTime? AsOf = null)
    : IQuery<Result<List<MaintenanceScheduleDto>>>;

public sealed class GetMaintenanceDueQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetMaintenanceDueQuery, Result<List<MaintenanceScheduleDto>>>
{
    public async Task<Result<List<MaintenanceScheduleDto>>> Handle(GetMaintenanceDueQuery request, CancellationToken ct)
    {
        var today = (request.AsOf ?? DateTime.Now).Date;
        var schedules = await uow.Maintenance.GetActiveSchedulesWithAssetsAsync(request.Department, request.Location, ct);

        var due = schedules
            .Select(s => MaintenanceDtoFactory.ToDto(s, today))
            .Where(d => request.WithinDays is { } days ? d.DaysUntilDue <= days : d.DueState != MaintenanceDueState.Upcoming)
            .OrderBy(d => d.NextDueDate).ThenBy(d => d.AssetNumber)
            .ToList();

        return Result<List<MaintenanceScheduleDto>>.Success(due, ApplicationConstants.MessageResponse.Got);
    }
}

public sealed record CreateMaintenanceScheduleCommand(
    int AssetId, string Title, int IntervalMonths, DateTime? FirstDueDate, int LeadDays, string? CreatedBy)
    : ICommand<Result<MaintenanceScheduleDto>>;

public sealed class CreateMaintenanceScheduleCommandValidator : AbstractValidator<CreateMaintenanceScheduleCommand>
{
    public CreateMaintenanceScheduleCommandValidator()
    {
        RuleFor(x => x.AssetId).GreaterThan(0);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.IntervalMonths).InclusiveBetween(1, 120);
        RuleFor(x => x.LeadDays).InclusiveBetween(0, 365);
    }
}

public sealed class CreateMaintenanceScheduleCommandHandler(IUnitOfWork uow)
    : IRequestHandler<CreateMaintenanceScheduleCommand, Result<MaintenanceScheduleDto>>
{
    public async Task<Result<MaintenanceScheduleDto>> Handle(CreateMaintenanceScheduleCommand request, CancellationToken ct)
    {
        var asset = await uow.Assets.GetActiveByIdAsync(request.AssetId, ct);
        if (asset is null)
            return Result<MaintenanceScheduleDto>.NotFound(ApplicationConstants.MessageResponse.NotFound);

        if (await uow.Maintenance.ActiveScheduleTitleExistsAsync(asset.Id, request.Title, null, ct))
            return Result<MaintenanceScheduleDto>.Fail("This asset already has an active schedule with that title.");

        var now = DateTime.Now;
        var schedule = new MaintenanceSchedule
        {
            AssetId = asset.Id,
            Asset = asset,
            Title = request.Title.Trim(),
            IntervalMonths = request.IntervalMonths,
            // Without a first due date the cycle starts from the last service, or from today when there is none.
            NextDueDate = (request.FirstDueDate ?? (asset.LastMaintenanceDate ?? now).AddMonths(request.IntervalMonths)).Date,
            LeadDays = request.LeadDays,
            Status = StatusCode.Active,
            CreatedAt = now,
            CreatedBy = request.CreatedBy
        };

        uow.Maintenance.Add(schedule);
        await uow.SaveChangesAsync(ct);

        return Result<MaintenanceScheduleDto>.Success(
            MaintenanceDtoFactory.ToDto(schedule, now.Date), ApplicationConstants.MessageResponse.Created, HttpStatus.Created);
    }
}

public sealed record UpdateMaintenanceScheduleCommand(
    int Id, string Title, int IntervalMonths, DateTime NextDueDate, int LeadDays, bool Active, string? UpdatedBy)
    : ICommand<Result<MaintenanceScheduleDto>>;

public sealed class UpdateMaintenanceScheduleCommandValidator : AbstractValidator<UpdateMaintenanceScheduleCommand>
{
    public UpdateMaintenanceScheduleCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.IntervalMonths).InclusiveBetween(1, 120);
        RuleFor(x => x.LeadDays).InclusiveBetween(0, 365);
    }
}

public sealed class UpdateMaintenanceScheduleCommandHandler(IUnitOfWork uow)
    : IRequestHandler<UpdateMaintenanceScheduleCommand, Result<MaintenanceScheduleDto>>
{
    public async Task<Result<MaintenanceScheduleDto>> Handle(UpdateMaintenanceScheduleCommand request, CancellationToken ct)
    {
        var schedule = await uow.Maintenance.FindScheduleWithAssetAsync(request.Id, ct);
        if (schedule is null)
            return Result<MaintenanceScheduleDto>.NotFound(ApplicationConstants.MessageResponse.NotFound);

        if (request.Active && await uow.Maintenance.ActiveScheduleTitleExistsAsync(schedule.AssetId, request.Title, schedule.Id, ct))
            return Result<MaintenanceScheduleDto>.Fail("This asset already has an active schedule with that title.");

        schedule.Title = request.Title.Trim();
        schedule.IntervalMonths = request.IntervalMonths;
        schedule.NextDueDate = request.NextDueDate.Date;
        schedule.LeadDays = request.LeadDays;
        schedule.Status = request.Active ? StatusCode.Active : StatusCode.Inactive;
        schedule.UpdatedAt = DateTime.Now;
        schedule.UpdatedBy = request.UpdatedBy;

        await uow.SaveChangesAsync(ct);
        return Result<MaintenanceScheduleDto>.Success(
            MaintenanceDtoFactory.ToDto(schedule, DateTime.Today), ApplicationConstants.MessageResponse.Updated);
    }
}
