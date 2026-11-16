using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Common.Constants;
using AssetManagement.Application.Common.Messaging;
using AssetManagement.Application.Common.Models;
using AssetManagement.Application.Contracts.Onboarding;
using AssetManagement.Domain.Enums;
using MediatR;

namespace AssetManagement.Application.Features.Depreciation;

public sealed record GetAssetDepreciationQuery(int AssetId, DateTime? AsOf = null) : IQuery<Result<AssetDepreciationDto>>;

public sealed class GetAssetDepreciationQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetAssetDepreciationQuery, Result<AssetDepreciationDto>>
{
    public async Task<Result<AssetDepreciationDto>> Handle(GetAssetDepreciationQuery request, CancellationToken ct)
    {
        var asset = await uow.Assets.GetActiveByIdAsync(request.AssetId, ct);
        if (asset is null)
            return Result<AssetDepreciationDto>.Fail(ApplicationConstants.MessageResponse.NotFound, HttpStatus.NotFound);

        var profile = asset.DepreciationProfileId is { } id ? await uow.DepreciationProfiles.FindAsync(id, ct) : null;

        return Result<AssetDepreciationDto>.Success(
            DepreciationDtoFactory.ToDto(asset, profile, request.AsOf ?? DateTime.Now), ApplicationConstants.MessageResponse.Got);
    }
}

public sealed record GetDepreciationSummaryQuery(string? Department, string? Location, int? ProfileId, DateTime? AsOf = null)
    : IQuery<Result<DepreciationSummaryDto>>;

public sealed class GetDepreciationSummaryQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetDepreciationSummaryQuery, Result<DepreciationSummaryDto>>
{
    public async Task<Result<DepreciationSummaryDto>> Handle(GetDepreciationSummaryQuery request, CancellationToken ct)
    {
        var asOf = request.AsOf ?? DateTime.Now;
        var assets = await uow.Assets.GetForDepreciationAsync(request.Department, request.Location, request.ProfileId, ct);
        var profiles = (await uow.DepreciationProfiles.GetAllAsync(activeOnly: false, ct)).ToDictionary(p => p.Id, p => p.Code);

        var rows = assets.Select(a =>
        {
            var d = a.CalculateDepreciation(asOf);
            return new
            {
                a.Currency,
                a.Department,
                ProfileCode = a.DepreciationProfileId is { } id ? profiles.GetValueOrDefault(id) : null,
                d.Cost,
                d.Accumulated,
                d.BookValue
            };
        }).ToList();

        var summary = new DepreciationSummaryDto
        {
            AsOf = asOf,
            Totals = rows.GroupBy(r => r.Currency).OrderBy(g => g.Key).Select(g => new DepreciationTotalDto
            {
                Currency = g.Key,
                AssetCount = g.Count(),
                Cost = g.Sum(x => x.Cost),
                AccumulatedDepreciation = g.Sum(x => x.Accumulated),
                BookValue = g.Sum(x => x.BookValue)
            }).ToList(),
            Groups = rows.GroupBy(r => new { r.Currency, r.Department, r.ProfileCode })
                .OrderBy(g => g.Key.Currency).ThenBy(g => g.Key.Department).ThenBy(g => g.Key.ProfileCode)
                .Select(g => new DepreciationGroupDto
                {
                    Currency = g.Key.Currency,
                    Department = g.Key.Department,
                    ProfileCode = g.Key.ProfileCode,
                    AssetCount = g.Count(),
                    Cost = g.Sum(x => x.Cost),
                    AccumulatedDepreciation = g.Sum(x => x.Accumulated),
                    BookValue = g.Sum(x => x.BookValue)
                }).ToList()
        };

        return Result<DepreciationSummaryDto>.Success(summary, ApplicationConstants.MessageResponse.Got);
    }
}
