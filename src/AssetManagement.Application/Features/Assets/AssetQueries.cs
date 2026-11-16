using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Abstractions.Services;
using AssetManagement.Application.Common.Constants;
using AssetManagement.Application.Common.Messaging;
using AssetManagement.Application.Common.Models;
using AssetManagement.Application.Contracts;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Enums;
using MediatR;

namespace AssetManagement.Application.Features.Assets;

public sealed record GetAssetsPagedQuery(string? SearchBy, string? Search, int PageNumber, int PageSize, DateTime? UpdatedSince = null)
    : IQuery<PaginatedResult<Asset>>;

public sealed class GetAssetsPagedQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetAssetsPagedQuery, PaginatedResult<Asset>>
{
    public async Task<PaginatedResult<Asset>> Handle(GetAssetsPagedQuery request, CancellationToken ct)
    {
        var (items, total) = await uow.Assets.GetPagedAsync(
            request.SearchBy, request.Search, request.PageNumber, request.PageSize, request.UpdatedSince, ct);

        return PaginatedResult<Asset>.Success(items, total, request.PageNumber, request.PageSize);
    }
}

public sealed record GetAssetSummaryQuery : IQuery<Result<TotalAssetsViewModel>>;

public sealed class GetAssetSummaryQueryHandler(IAssetSummaryReader reader, IUnitOfWork uow)
    : IRequestHandler<GetAssetSummaryQuery, Result<TotalAssetsViewModel>>
{
    public async Task<Result<TotalAssetsViewModel>> Handle(GetAssetSummaryQuery request, CancellationToken ct)
    {
        var summary = await reader.GetAsync(ct);

        var now = DateTime.Now;
        var depreciation = (await uow.Assets.GetForDepreciationAsync(null, null, null, ct))
            .Select(a => (a.Currency, Result: a.CalculateDepreciation(now)))
            .ToList();

        decimal Accumulated(string currency) => depreciation.Where(d => d.Currency == currency).Sum(d => d.Result.Accumulated);
        decimal Book(string currency) => depreciation.Where(d => d.Currency == currency).Sum(d => d.Result.BookValue);

        summary.TotalDepreciatedKhr = Accumulated("KHR");
        summary.TotalDepreciatedUsd = Accumulated("USD");
        summary.TotalBookValueKhr = Book("KHR");
        summary.TotalBookValueUsd = Book("USD");

        return Result<TotalAssetsViewModel>.Success(summary);
    }
}

public sealed record GetAssetByNumberQuery(string AssetNumber) : IQuery<Result<Asset>>;

public sealed class GetAssetByNumberQueryHandler(IUnitOfWork uow) : IRequestHandler<GetAssetByNumberQuery, Result<Asset>>
{
    public async Task<Result<Asset>> Handle(GetAssetByNumberQuery request, CancellationToken ct)
    {
        var asset = string.IsNullOrWhiteSpace(request.AssetNumber) ? null : await uow.Assets.GetActiveByNumberAsync(request.AssetNumber, ct);
        return asset is null
            ? Result<Asset>.Fail("No asset has that asset number.", HttpStatus.NotFound)
            : Result<Asset>.Success(asset, ApplicationConstants.MessageResponse.Got);
    }
}

public sealed record GetAssetByIdQuery(int Id) : IQuery<Result<Asset>>;

public sealed class GetAssetByIdQueryHandler(IUnitOfWork uow) : IRequestHandler<GetAssetByIdQuery, Result<Asset>>
{
    public async Task<Result<Asset>> Handle(GetAssetByIdQuery request, CancellationToken ct)
    {
        var asset = await uow.Assets.GetActiveByIdAsync(request.Id, ct);
        return asset is null
            ? Result<Asset>.Fail(ApplicationConstants.MessageResponse.NotFound, HttpStatus.NotFound)
            : Result<Asset>.Success(asset, ApplicationConstants.MessageResponse.Got);
    }
}

public sealed record GetAssetBySlugQuery(string Slug) : IQuery<Result<Asset>>;

public sealed class GetAssetBySlugQueryHandler(IUnitOfWork uow) : IRequestHandler<GetAssetBySlugQuery, Result<Asset>>
{
    public async Task<Result<Asset>> Handle(GetAssetBySlugQuery request, CancellationToken ct)
    {
        var asset = await uow.Assets.GetActiveBySlugAsync(request.Slug, ct);
        return asset is null
            ? Result<Asset>.Fail(ApplicationConstants.MessageResponse.NotFound, HttpStatus.NotFound)
            : Result<Asset>.Success(asset, ApplicationConstants.MessageResponse.Got);
    }
}

public sealed record GetAssetQrCodeQuery(int Id) : IQuery<Result<AssetQrCodeDto>>;

public sealed class GetAssetQrCodeQueryHandler(IUnitOfWork uow, IQrCodeService qrCodeService)
    : IRequestHandler<GetAssetQrCodeQuery, Result<AssetQrCodeDto>>
{
    public async Task<Result<AssetQrCodeDto>> Handle(GetAssetQrCodeQuery request, CancellationToken ct)
    {
        var asset = await uow.Assets.GetActiveByIdAsync(request.Id, ct);
        if (asset is null)
            return Result<AssetQrCodeDto>.Fail(ApplicationConstants.MessageResponse.NotFound, HttpStatus.NotFound);

        return Result<AssetQrCodeDto>.Success(new AssetQrCodeDto
        {
            Asset = asset,
            QrCodeBase64 = qrCodeService.GenerateAssetQrCodeBase64(asset)
        });
    }
}
