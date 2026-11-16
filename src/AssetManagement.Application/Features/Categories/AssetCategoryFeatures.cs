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

namespace AssetManagement.Application.Features.Categories;

internal static class AssetCategoryMapper
{
    public static AssetCategoryDto ToDto(AssetCategory c, IReadOnlyDictionary<int, string> profileCodes, IReadOnlyDictionary<int, int> assetCounts) => new()
    {
        Id = c.Id,
        Code = c.Code,
        Name = c.Name,
        Description = c.Description,
        DefaultProfileId = c.DefaultProfileId,
        DefaultProfileCode = c.DefaultProfileId is { } id ? profileCodes.GetValueOrDefault(id) : null,
        Status = c.Status,
        AssetCount = assetCounts.GetValueOrDefault(c.Id),
        UpdatedAt = c.UpdatedAt ?? c.CreatedAt
    };

    public static async Task<Dictionary<int, string>> ProfileCodesAsync(IUnitOfWork uow, CancellationToken ct) =>
        (await uow.DepreciationProfiles.GetAllAsync(activeOnly: false, ct)).ToDictionary(p => p.Id, p => p.Code);

    public static async Task<string?> ValidateProfileAsync(IUnitOfWork uow, int? profileId, CancellationToken ct)
    {
        if (profileId is not { } id) return null;

        var profile = await uow.DepreciationProfiles.FindAsync(id, ct);
        return profile is null || profile.Status != StatusCode.Active
            ? $"Depreciation profile {id} was not found or is not active."
            : null;
    }
}

public sealed record GetAssetCategoriesQuery(bool ActiveOnly = true, DateTime? UpdatedSince = null)
    : IQuery<Result<List<AssetCategoryDto>>>;

public sealed class GetAssetCategoriesQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetAssetCategoriesQuery, Result<List<AssetCategoryDto>>>
{
    public async Task<Result<List<AssetCategoryDto>>> Handle(GetAssetCategoriesQuery request, CancellationToken ct)
    {
        // A sync request must also receive categories that were deactivated, so the client can drop them.
        var activeOnly = request.ActiveOnly && request.UpdatedSince is null;
        var categories = await uow.AssetCategories.GetAllAsync(activeOnly, request.UpdatedSince, ct);
        var profiles = await AssetCategoryMapper.ProfileCodesAsync(uow, ct);
        var counts = await uow.AssetCategories.GetAssetCountsAsync(ct);

        return Result<List<AssetCategoryDto>>.Success(
            categories.Select(c => AssetCategoryMapper.ToDto(c, profiles, counts)).ToList(), ApplicationConstants.MessageResponse.Got);
    }
}

public sealed record GetAssetCategoriesPagedQuery(string? Search, string? Status, int PageNumber, int PageSize)
    : IQuery<PaginatedResult<AssetCategoryDto>>;

public sealed class GetAssetCategoriesPagedQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetAssetCategoriesPagedQuery, PaginatedResult<AssetCategoryDto>>
{
    public async Task<PaginatedResult<AssetCategoryDto>> Handle(GetAssetCategoriesPagedQuery request, CancellationToken ct)
    {
        var (items, total) = await uow.AssetCategories.GetPagedAsync(request.Search, request.Status, request.PageNumber, request.PageSize, ct);
        var profiles = await AssetCategoryMapper.ProfileCodesAsync(uow, ct);
        var counts = await uow.AssetCategories.GetAssetCountsAsync(ct);

        return PaginatedResult<AssetCategoryDto>.Success(
            items.Select(c => AssetCategoryMapper.ToDto(c, profiles, counts)).ToList(), total, request.PageNumber, request.PageSize);
    }
}

public sealed record GetAssetCategoryByIdQuery(int Id) : IQuery<Result<AssetCategoryDto>>;

public sealed class GetAssetCategoryByIdQueryHandler(IUnitOfWork uow) : IRequestHandler<GetAssetCategoryByIdQuery, Result<AssetCategoryDto>>
{
    public async Task<Result<AssetCategoryDto>> Handle(GetAssetCategoryByIdQuery request, CancellationToken ct)
    {
        var category = await uow.AssetCategories.FindAsync(request.Id, ct);
        if (category is null)
            return Result<AssetCategoryDto>.NotFound(ApplicationConstants.MessageResponse.NotFound);

        var profiles = await AssetCategoryMapper.ProfileCodesAsync(uow, ct);
        var counts = await uow.AssetCategories.GetAssetCountsAsync(ct);
        return Result<AssetCategoryDto>.Success(AssetCategoryMapper.ToDto(category, profiles, counts), ApplicationConstants.MessageResponse.Got);
    }
}

public sealed record CreateAssetCategoryCommand(string Code, string Name, string? Description, int? DefaultProfileId, string? CreatedBy)
    : ICommand<Result<AssetCategoryDto>>;

public sealed class CreateAssetCategoryCommandValidator : AbstractValidator<CreateAssetCategoryCommand>
{
    public CreateAssetCategoryCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(30)
            .Matches("^[A-Za-z0-9][A-Za-z0-9_-]*$").WithMessage("Code may only contain letters, digits, '_' and '-'.");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Description).MaximumLength(500);
    }
}

public sealed class CreateAssetCategoryCommandHandler(IUnitOfWork uow)
    : IRequestHandler<CreateAssetCategoryCommand, Result<AssetCategoryDto>>
{
    public async Task<Result<AssetCategoryDto>> Handle(CreateAssetCategoryCommand request, CancellationToken ct)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await uow.AssetCategories.CodeExistsAsync(code, ct))
            return Result<AssetCategoryDto>.Fail(ApplicationConstants.MessageResponse.Exists);

        var profileError = await AssetCategoryMapper.ValidateProfileAsync(uow, request.DefaultProfileId, ct);
        if (profileError is not null) return Result<AssetCategoryDto>.Fail(profileError);

        var category = new AssetCategory
        {
            Code = code,
            Name = request.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            DefaultProfileId = request.DefaultProfileId,
            Status = StatusCode.Active,
            CreatedBy = request.CreatedBy
        };

        uow.AssetCategories.Add(category);
        await uow.SaveChangesAsync(ct);

        var profiles = await AssetCategoryMapper.ProfileCodesAsync(uow, ct);
        return Result<AssetCategoryDto>.Success(
            AssetCategoryMapper.ToDto(category, profiles, new Dictionary<int, int>()), ApplicationConstants.MessageResponse.Created, HttpStatus.Created);
    }
}

public sealed record UpdateAssetCategoryCommand(int Id, string Name, string? Description, int? DefaultProfileId, bool Active, string? UpdatedBy)
    : ICommand<Result<AssetCategoryDto>>;

public sealed class UpdateAssetCategoryCommandValidator : AbstractValidator<UpdateAssetCategoryCommand>
{
    public UpdateAssetCategoryCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Description).MaximumLength(500);
    }
}

public sealed class UpdateAssetCategoryCommandHandler(IUnitOfWork uow)
    : IRequestHandler<UpdateAssetCategoryCommand, Result<AssetCategoryDto>>
{
    public async Task<Result<AssetCategoryDto>> Handle(UpdateAssetCategoryCommand request, CancellationToken ct)
    {
        var category = await uow.AssetCategories.FindAsync(request.Id, ct);
        if (category is null)
            return Result<AssetCategoryDto>.NotFound(ApplicationConstants.MessageResponse.NotFound);

        if (request.DefaultProfileId != category.DefaultProfileId)
        {
            var profileError = await AssetCategoryMapper.ValidateProfileAsync(uow, request.DefaultProfileId, ct);
            if (profileError is not null) return Result<AssetCategoryDto>.Fail(profileError);
        }

        category.Name = request.Name.Trim();
        category.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        category.DefaultProfileId = request.DefaultProfileId;
        category.Status = request.Active ? StatusCode.Active : StatusCode.Inactive;
        category.UpdatedAt = DateTime.Now;
        category.UpdatedBy = request.UpdatedBy;

        await uow.SaveChangesAsync(ct);

        var profiles = await AssetCategoryMapper.ProfileCodesAsync(uow, ct);
        var counts = await uow.AssetCategories.GetAssetCountsAsync(ct);
        return Result<AssetCategoryDto>.Success(AssetCategoryMapper.ToDto(category, profiles, counts), ApplicationConstants.MessageResponse.Updated);
    }
}

public sealed record AssignAssetCategoryCommand(int AssetId, int? CategoryId) : ICommand<Result>;

public sealed class AssignAssetCategoryCommandHandler(IUnitOfWork uow) : IRequestHandler<AssignAssetCategoryCommand, Result>
{
    public async Task<Result> Handle(AssignAssetCategoryCommand request, CancellationToken ct)
    {
        var asset = await uow.Assets.GetActiveByIdAsync(request.AssetId, ct);
        if (asset is null)
            return Result.Fail(ApplicationConstants.MessageResponse.NotFound, HttpStatus.NotFound);

        if (request.CategoryId is { } id && id != asset.CategoryId)
        {
            var category = await uow.AssetCategories.FindAsync(id, ct);
            if (category is null || category.Status != StatusCode.Active)
                return Result.Fail($"Category {id} was not found or is not active.");
        }

        asset.CategoryId = request.CategoryId;
        asset.UpdatedAt = DateTime.Now;
        await uow.SaveChangesAsync(ct);

        return Result.Success(ApplicationConstants.MessageResponse.Updated);
    }
}
