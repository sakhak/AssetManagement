using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Common;
using AssetManagement.Application.Common.Constants;
using AssetManagement.Application.Common.Messaging;
using AssetManagement.Application.Common.Models;
using AssetManagement.Application.Contracts.Responses;
using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Enums;
using FluentValidation;
using MapsterMapper;
using MediatR;

namespace AssetManagement.Application.Features.Onboarding;

public sealed class TagAssetInput
{
    public string AssetNumber { get; set; } = string.Empty;
    public string? AssetName { get; set; }
    public string? Description { get; set; }
    public string Department { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string? Status { get; set; }
}

public sealed record TagAssetsFromGoodsReceiptCommand(
    int GoodsReceiptLineId,
    List<TagAssetInput> Assets,
    int? DepreciationProfileId,
    DateTime? DepreciationStartDate) : ICommand<Result<List<AssetResponse>>>;

public sealed class TagAssetsFromGoodsReceiptCommandValidator : AbstractValidator<TagAssetsFromGoodsReceiptCommand>
{
    public TagAssetsFromGoodsReceiptCommandValidator()
    {
        RuleFor(x => x.GoodsReceiptLineId).GreaterThan(0);
        RuleFor(x => x.Assets).NotEmpty().WithMessage("At least one asset is required.");
        RuleForEach(x => x.Assets).ChildRules(a =>
        {
            a.RuleFor(i => i.AssetNumber).NotEmpty().MaximumLength(150);
            a.RuleFor(i => i.AssetName).MaximumLength(150);
            a.RuleFor(i => i.Description).MaximumLength(255);
            a.RuleFor(i => i.Department).NotEmpty().MaximumLength(150);
            a.RuleFor(i => i.Location).NotEmpty().MaximumLength(150);
            a.RuleFor(i => i.Status).MaximumLength(150);
        });
        RuleFor(x => x.Assets)
            .Must(a => a.Select(i => i.AssetNumber.Trim().ToLowerInvariant()).Distinct().Count() == a.Count)
            .WithMessage("Asset numbers must be unique within the request.");
    }
}

public sealed class TagAssetsFromGoodsReceiptCommandHandler(IUnitOfWork uow, ISlugGenerator slugGenerator, IMapper mapper)
    : IRequestHandler<TagAssetsFromGoodsReceiptCommand, Result<List<AssetResponse>>>
{
    public async Task<Result<List<AssetResponse>>> Handle(TagAssetsFromGoodsReceiptCommand request, CancellationToken ct)
    {
        var line = await uow.GoodsReceipts.FindLineAsync(request.GoodsReceiptLineId, ct);
        if (line?.GoodsReceipt?.PurchaseOrder is null || line.PurchaseOrderLine is null)
            return Result<List<AssetResponse>>.Fail("Goods receipt line not found.", HttpStatus.NotFound);

        var receipt = line.GoodsReceipt;
        var order = receipt.PurchaseOrder;
        var poLine = line.PurchaseOrderLine;

        var tagged = (await uow.GoodsReceipts.GetTaggedCountsAsync([line.Id], ct)).GetValueOrDefault(line.Id);
        var remaining = line.QuantityReceived - tagged;
        if (request.Assets.Count > remaining)
            return Result<List<AssetResponse>>.Fail($"Only {remaining} received unit(s) are left to tag, cannot tag {request.Assets.Count}.");

        var numbers = request.Assets.Select(a => a.AssetNumber.Trim()).ToList();
        var existing = await uow.Assets.GetExistingAssetNumbersAsync(numbers, ct);
        if (existing.Count > 0)
            return Result<List<AssetResponse>>.Fail($"Asset number(s) already in use: {string.Join(", ", existing)}.");

        var category = string.IsNullOrWhiteSpace(poLine.CategoryCode)
            ? null
            : await uow.AssetCategories.FindByCodeAsync(poLine.CategoryCode, ct);

        var profileId = request.DepreciationProfileId ?? poLine.DepreciationProfileId ?? category?.DefaultProfileId;
        DepreciationProfile? profile = null;
        if (profileId is { } id)
        {
            profile = await uow.DepreciationProfiles.FindAsync(id, ct);
            if (profile is null || profile.Status != StatusCode.Active)
                return Result<List<AssetResponse>>.Fail($"Depreciation profile {id} was not found or is not active.");
        }

        var created = new List<Asset>();
        foreach (var input in request.Assets)
        {
            var asset = new Asset
            {
                AssetNumber = input.AssetNumber.Trim(),
                AssetName = string.IsNullOrWhiteSpace(input.AssetName) ? poLine.Description : input.AssetName.Trim(),
                Description = string.IsNullOrWhiteSpace(input.Description) ? poLine.Description : input.Description.Trim(),
                Department = input.Department.Trim(),
                Location = input.Location.Trim(),
                Status = string.IsNullOrWhiteSpace(input.Status) ? AssetStatus.Available : input.Status.Trim(),
                PurchaseCost = poLine.UnitCost,
                PurchaseDate = receipt.ReceivedDate,
                Currency = order.Currency,
                GoodsReceiptLineId = line.Id,
                CategoryId = category?.Id,
                Slug = await slugGenerator.GenerateUniqueAssetSlugAsync(ct)
            };

            if (profile is not null)
                asset.ApplyDepreciationProfile(profile, request.DepreciationStartDate ?? receipt.ReceivedDate);

            uow.Assets.Add(asset);
            created.Add(asset);
        }

        await uow.SaveChangesAsync(ct);

        return Result<List<AssetResponse>>.Success(
            created.Select(a => mapper.Map<AssetResponse>(a)).ToList(), ApplicationConstants.MessageResponse.Created);
    }
}
