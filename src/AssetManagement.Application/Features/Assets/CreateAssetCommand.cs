using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Common;
using AssetManagement.Application.Common.Constants;
using AssetManagement.Application.Common.Messaging;
using AssetManagement.Application.Common.Models;
using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Entities;
using FluentValidation;
using MapsterMapper;
using MediatR;

namespace AssetManagement.Application.Features.Assets;

public sealed record CreateAssetCommand : ICommand<Result<Asset>>
{
    public string AssetNumber { get; init; } = string.Empty;
    public string AssetName { get; init; } = string.Empty;
    public string Department { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public DateTime PurchaseDate { get; init; } = DateTime.Now;
    public decimal PurchaseCost { get; init; }
    public string Currency { get; init; } = "USD";
    public string Status { get; init; } = string.Empty;
    public string Location { get; init; } = string.Empty;
    public DateTime? LastMaintenanceDate { get; init; }
    public int? CategoryId { get; init; }
    public byte[]? ImageData { get; init; }
    public string? ImageFileName { get; init; }
    public string? ImageContentType { get; init; }
}

public sealed class CreateAssetCommandValidator : AbstractValidator<CreateAssetCommand>
{
    public const long MaxImageSizeBytes = 5 * 1024 * 1024;

    public CreateAssetCommandValidator()
    {
        RuleFor(x => x.AssetNumber).NotEmpty().MaximumLength(150);
        RuleFor(x => x.AssetName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Department).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(255);
        RuleFor(x => x.Currency).MaximumLength(50);
        RuleFor(x => x.Status).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Location).NotEmpty().MaximumLength(150);
        RuleFor(x => x.ImageData!.Length).LessThanOrEqualTo((int)MaxImageSizeBytes)
            .When(x => x.ImageData is not null)
            .WithMessage("File size exceeds the 5MB limit.");
    }
}

public sealed class CreateAssetCommandHandler(IUnitOfWork uow, IMapper mapper, ISlugGenerator slugGenerator)
    : IRequestHandler<CreateAssetCommand, Result<Asset>>
{
    public async Task<Result<Asset>> Handle(CreateAssetCommand request, CancellationToken ct)
    {
        if (request.CategoryId is { } categoryId)
        {
            var category = await uow.AssetCategories.FindAsync(categoryId, ct);
            if (category is null || category.Status != StatusCode.Active)
                return Result<Asset>.Fail($"Category {categoryId} was not found or is not active.");
        }

        var asset = mapper.Map<Asset>(request);

        if (request.ImageData is { Length: > 0 } && request.ImageFileName is not null && request.ImageContentType is not null)
        {
            asset.File = new FileStorage
            {
                FileName = request.ImageFileName,
                FileType = request.ImageContentType,
                FileData = request.ImageData,
                UploadDate = DateTime.Now
            };
        }

        asset.Slug = await slugGenerator.GenerateUniqueAssetSlugAsync(ct);
        uow.Assets.Add(asset);
        await uow.SaveChangesAsync(ct);

        return Result<Asset>.Success(asset, ApplicationConstants.MessageResponse.Created);
    }
}
