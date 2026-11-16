using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Common.Constants;
using AssetManagement.Application.Common.Messaging;
using AssetManagement.Application.Common.Models;
using AssetManagement.Application.Contracts.Onboarding;
using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Enums;
using FluentValidation;
using MediatR;

namespace AssetManagement.Application.Features.Depreciation;

public sealed record AssignDepreciationProfileCommand(int AssetId, int ProfileId, DateTime? StartDate)
    : ICommand<Result<AssetDepreciationDto>>;

public sealed class AssignDepreciationProfileCommandValidator : AbstractValidator<AssignDepreciationProfileCommand>
{
    public AssignDepreciationProfileCommandValidator()
    {
        RuleFor(x => x.AssetId).GreaterThan(0);
        RuleFor(x => x.ProfileId).GreaterThan(0);
    }
}

public sealed class AssignDepreciationProfileCommandHandler(IUnitOfWork uow)
    : IRequestHandler<AssignDepreciationProfileCommand, Result<AssetDepreciationDto>>
{
    public async Task<Result<AssetDepreciationDto>> Handle(AssignDepreciationProfileCommand request, CancellationToken ct)
    {
        var asset = await uow.Assets.GetActiveByIdAsync(request.AssetId, ct);
        if (asset is null)
            return Result<AssetDepreciationDto>.Fail(ApplicationConstants.MessageResponse.NotFound, HttpStatus.NotFound);

        var profile = await uow.DepreciationProfiles.FindAsync(request.ProfileId, ct);
        if (profile is null)
            return Result<AssetDepreciationDto>.Fail("Depreciation profile not found.", HttpStatus.NotFound);

        if (profile.Status != StatusCode.Active)
            return Result<AssetDepreciationDto>.Fail("Depreciation profile is not active.");

        asset.ApplyDepreciationProfile(profile, request.StartDate);
        asset.UpdatedAt = DateTime.Now;
        await uow.SaveChangesAsync(ct);

        return Result<AssetDepreciationDto>.Success(
            DepreciationDtoFactory.ToDto(asset, profile, DateTime.Now), ApplicationConstants.MessageResponse.Updated);
    }
}
