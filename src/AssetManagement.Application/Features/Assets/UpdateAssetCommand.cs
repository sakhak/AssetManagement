using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Common.Constants;
using AssetManagement.Application.Common.Messaging;
using AssetManagement.Application.Common.Models;
using AssetManagement.Domain.Constants;
using FluentValidation;
using MediatR;

namespace AssetManagement.Application.Features.Assets;

public sealed record UpdateAssetCommand : ICommand<Result>
{
    public int Id { get; init; }
    public string AssetNumber { get; init; } = string.Empty;
    public string AssetName { get; init; } = string.Empty;
    public string Department { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public DateTime PurchaseDate { get; init; }
    public decimal PurchaseCost { get; init; }
    public string Status { get; init; } = string.Empty;
    public string Location { get; init; } = string.Empty;
    public int? CategoryId { get; init; }
}

public sealed class UpdateAssetCommandValidator : AbstractValidator<UpdateAssetCommand>
{
    public UpdateAssetCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.AssetNumber).NotEmpty().MaximumLength(150);
        RuleFor(x => x.AssetName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Department).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(255);
        RuleFor(x => x.Status).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Location).NotEmpty().MaximumLength(150);
    }
}

public sealed class UpdateAssetCommandHandler(IUnitOfWork uow) : IRequestHandler<UpdateAssetCommand, Result>
{
    public async Task<Result> Handle(UpdateAssetCommand request, CancellationToken ct)
    {
        var asset = await uow.Assets.FindAsync(request.Id, ct);

        if (asset is not null)
        {
            if (request.CategoryId is { } categoryId && categoryId != asset.CategoryId)
            {
                var category = await uow.AssetCategories.FindAsync(categoryId, ct);
                if (category is null || category.Status != StatusCode.Active)
                    return Result.Fail($"Category {categoryId} was not found or is not active.");
            }

            asset.CategoryId = request.CategoryId;
            asset.UpdatedAt = DateTime.Now;
            asset.AssetNumber = request.AssetNumber;
            asset.AssetName = request.AssetName;
            asset.Department = request.Department;
            asset.Location = request.Location;
            asset.Status = request.Status;
            asset.PurchaseDate = request.PurchaseDate;
            asset.PurchaseCost = request.PurchaseCost;
            asset.Description = request.Description;
            await uow.SaveChangesAsync(ct);
        }

        return Result.Success(ApplicationConstants.MessageResponse.Updated);
    }
}
