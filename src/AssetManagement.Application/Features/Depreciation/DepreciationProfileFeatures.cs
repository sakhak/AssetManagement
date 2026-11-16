using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Common.Constants;
using AssetManagement.Application.Common.Messaging;
using AssetManagement.Application.Common.Models;
using AssetManagement.Application.Contracts.Onboarding;
using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Enums;
using FluentValidation;
using MediatR;

namespace AssetManagement.Application.Features.Depreciation;

public sealed record GetDepreciationProfilesQuery(bool ActiveOnly = true) : IQuery<Result<List<DepreciationProfileDto>>>;

public sealed class GetDepreciationProfilesQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetDepreciationProfilesQuery, Result<List<DepreciationProfileDto>>>
{
    public async Task<Result<List<DepreciationProfileDto>>> Handle(GetDepreciationProfilesQuery request, CancellationToken ct)
    {
        var profiles = await uow.DepreciationProfiles.GetAllAsync(request.ActiveOnly, ct);
        return Result<List<DepreciationProfileDto>>.Success(
            profiles.Select(DepreciationDtoFactory.ToDto).ToList(), ApplicationConstants.MessageResponse.Got);
    }
}

public sealed record CreateDepreciationProfileCommand(
    string Code, string Name, int UsefulLifeMonths, decimal SalvagePercent, string? CreatedBy)
    : ICommand<Result<DepreciationProfileDto>>;

public sealed class CreateDepreciationProfileCommandValidator : AbstractValidator<CreateDepreciationProfileCommand>
{
    public CreateDepreciationProfileCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.UsefulLifeMonths).InclusiveBetween(1, 1200);
        RuleFor(x => x.SalvagePercent).InclusiveBetween(0, 100);
    }
}

public sealed class CreateDepreciationProfileCommandHandler(IUnitOfWork uow)
    : IRequestHandler<CreateDepreciationProfileCommand, Result<DepreciationProfileDto>>
{
    public async Task<Result<DepreciationProfileDto>> Handle(CreateDepreciationProfileCommand request, CancellationToken ct)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await uow.DepreciationProfiles.CodeExistsAsync(code, ct))
            return Result<DepreciationProfileDto>.Fail(ApplicationConstants.MessageResponse.Exists);

        var profile = new DepreciationProfile
        {
            Code = code,
            Name = request.Name.Trim(),
            Method = DepreciationMethod.StraightLine,
            UsefulLifeMonths = request.UsefulLifeMonths,
            SalvagePercent = request.SalvagePercent,
            Status = StatusCode.Active,
            CreatedBy = request.CreatedBy
        };

        uow.DepreciationProfiles.Add(profile);
        await uow.SaveChangesAsync(ct);

        return Result<DepreciationProfileDto>.Success(DepreciationDtoFactory.ToDto(profile), ApplicationConstants.MessageResponse.Created);
    }
}

public sealed record UpdateDepreciationProfileCommand(
    int Id, string Name, int UsefulLifeMonths, decimal SalvagePercent, bool Active, string? UpdatedBy)
    : ICommand<Result<DepreciationProfileDto>>;

public sealed class UpdateDepreciationProfileCommandValidator : AbstractValidator<UpdateDepreciationProfileCommand>
{
    public UpdateDepreciationProfileCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.UsefulLifeMonths).InclusiveBetween(1, 1200);
        RuleFor(x => x.SalvagePercent).InclusiveBetween(0, 100);
    }
}

public sealed class UpdateDepreciationProfileCommandHandler(IUnitOfWork uow)
    : IRequestHandler<UpdateDepreciationProfileCommand, Result<DepreciationProfileDto>>
{
    public async Task<Result<DepreciationProfileDto>> Handle(UpdateDepreciationProfileCommand request, CancellationToken ct)
    {
        var profile = await uow.DepreciationProfiles.FindAsync(request.Id, ct);
        if (profile is null)
            return Result<DepreciationProfileDto>.Fail(ApplicationConstants.MessageResponse.NotFound, HttpStatus.NotFound);

        profile.Name = request.Name.Trim();
        profile.UsefulLifeMonths = request.UsefulLifeMonths;
        profile.SalvagePercent = request.SalvagePercent;
        profile.Status = request.Active ? StatusCode.Active : StatusCode.Inactive;
        profile.UpdatedAt = DateTime.Now;
        profile.UpdatedBy = request.UpdatedBy;

        await uow.SaveChangesAsync(ct);

        return Result<DepreciationProfileDto>.Success(DepreciationDtoFactory.ToDto(profile), ApplicationConstants.MessageResponse.Updated);
    }
}
