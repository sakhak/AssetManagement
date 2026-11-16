using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Abstractions.Services;
using AssetManagement.Application.Common.Constants;
using AssetManagement.Application.Common.Messaging;
using AssetManagement.Application.Common.Models;
using AssetManagement.Application.Contracts.Onboarding;
using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Enums;
using FluentValidation;
using MediatR;

namespace AssetManagement.Application.Features.Onboarding;

public sealed class PurchaseOrderLineInput
{
    public string Description { get; set; } = string.Empty;
    public string? CategoryCode { get; set; }
    public int? DepreciationProfileId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitCost { get; set; }
}

internal sealed class PurchaseOrderLineInputValidator : AbstractValidator<PurchaseOrderLineInput>
{
    public PurchaseOrderLineInputValidator()
    {
        RuleFor(x => x.Description).NotEmpty().MaximumLength(500);
        RuleFor(x => x.CategoryCode).MaximumLength(50);
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.UnitCost).GreaterThanOrEqualTo(0);
    }
}

public sealed record GetPurchaseOrdersPagedQuery(string? Search, string? Status, int PageNumber, int PageSize)
    : IQuery<PaginatedResult<PurchaseOrderDto>>;

public sealed class GetPurchaseOrdersPagedQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetPurchaseOrdersPagedQuery, PaginatedResult<PurchaseOrderDto>>
{
    public async Task<PaginatedResult<PurchaseOrderDto>> Handle(GetPurchaseOrdersPagedQuery request, CancellationToken ct)
    {
        var (items, total) = await uow.PurchaseOrders.GetPagedAsync(
            request.Search, request.Status, request.PageNumber, request.PageSize, ct);

        return PaginatedResult<PurchaseOrderDto>.Success(
            items.Select(o => OnboardingDtoFactory.ToDto(o, includeLines: false)).ToList(),
            total, request.PageNumber, request.PageSize);
    }
}

public sealed record GetPurchaseOrderByIdQuery(int Id) : IQuery<Result<PurchaseOrderDto>>;

public sealed class GetPurchaseOrderByIdQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetPurchaseOrderByIdQuery, Result<PurchaseOrderDto>>
{
    public async Task<Result<PurchaseOrderDto>> Handle(GetPurchaseOrderByIdQuery request, CancellationToken ct)
    {
        var order = await uow.PurchaseOrders.FindWithLinesAsync(request.Id, ct);
        if (order is null)
            return Result<PurchaseOrderDto>.Fail(ApplicationConstants.MessageResponse.NotFound, HttpStatus.NotFound);

        var received = await uow.PurchaseOrders.GetReceivedQuantitiesAsync(order.Id, ct);
        return Result<PurchaseOrderDto>.Success(OnboardingDtoFactory.ToDto(order, received), ApplicationConstants.MessageResponse.Got);
    }
}

public sealed record CreatePurchaseOrderCommand(
    string VendorName,
    Guid? SupplierId,
    DateTime? OrderDate,
    string? Currency,
    string? Remarks,
    List<PurchaseOrderLineInput> Lines,
    string? CreatedBy) : ICommand<Result<PurchaseOrderDto>>;

public sealed class CreatePurchaseOrderCommandValidator : AbstractValidator<CreatePurchaseOrderCommand>
{
    public CreatePurchaseOrderCommandValidator()
    {
        RuleFor(x => x.VendorName).NotEmpty().MaximumLength(250);
        RuleFor(x => x.Currency).MaximumLength(10);
        RuleFor(x => x.Remarks).MaximumLength(1000);
        RuleFor(x => x.Lines).NotEmpty().WithMessage("At least one line is required.");
        RuleForEach(x => x.Lines).SetValidator(new PurchaseOrderLineInputValidator());
    }
}

internal static class PurchaseOrderLineBuilder
{
    public static async Task<string?> ValidateProfilesAsync(IUnitOfWork uow, IEnumerable<PurchaseOrderLineInput> lines, CancellationToken ct)
    {
        foreach (var id in lines.Where(l => l.DepreciationProfileId.HasValue).Select(l => l.DepreciationProfileId!.Value).Distinct())
        {
            var profile = await uow.DepreciationProfiles.FindAsync(id, ct);
            if (profile is null || profile.Status != StatusCode.Active)
                return $"Depreciation profile {id} was not found or is not active.";
        }

        return null;
    }

    public static async Task<string?> ValidateCategoriesAsync(IUnitOfWork uow, IEnumerable<PurchaseOrderLineInput> lines, CancellationToken ct)
    {
        var codes = lines.Where(l => !string.IsNullOrWhiteSpace(l.CategoryCode))
            .Select(l => l.CategoryCode!.Trim().ToUpperInvariant()).Distinct();

        foreach (var code in codes)
        {
            var category = await uow.AssetCategories.FindByCodeAsync(code, ct);
            if (category is null || category.Status != StatusCode.Active)
                return $"Category '{code}' was not found or is not active.";
        }

        return null;
    }

    public static List<PurchaseOrderLine> Build(IEnumerable<PurchaseOrderLineInput> lines) =>
        lines.Select((l, i) => new PurchaseOrderLine
        {
            LineNo = i + 1,
            Description = l.Description.Trim(),
            CategoryCode = string.IsNullOrWhiteSpace(l.CategoryCode) ? null : l.CategoryCode.Trim().ToUpperInvariant(),
            DepreciationProfileId = l.DepreciationProfileId,
            Quantity = l.Quantity,
            UnitCost = l.UnitCost
        }).ToList();
}

public sealed class CreatePurchaseOrderCommandHandler(IUnitOfWork uow, IDocumentNumberGenerator numbers)
    : IRequestHandler<CreatePurchaseOrderCommand, Result<PurchaseOrderDto>>
{
    public async Task<Result<PurchaseOrderDto>> Handle(CreatePurchaseOrderCommand request, CancellationToken ct)
    {
        var profileError = await PurchaseOrderLineBuilder.ValidateProfilesAsync(uow, request.Lines, ct);
        if (profileError is not null) return Result<PurchaseOrderDto>.Fail(profileError);

        var categoryError = await PurchaseOrderLineBuilder.ValidateCategoriesAsync(uow, request.Lines, ct);
        if (categoryError is not null) return Result<PurchaseOrderDto>.Fail(categoryError);

        var order = new PurchaseOrder
        {
            PoNumber = await numbers.NextPurchaseOrderNumberAsync(ct),
            SupplierId = request.SupplierId,
            VendorName = request.VendorName.Trim(),
            OrderDate = request.OrderDate ?? DateTime.Now,
            Currency = string.IsNullOrWhiteSpace(request.Currency) ? "USD" : request.Currency.Trim().ToUpperInvariant(),
            Remarks = request.Remarks,
            Status = PurchaseOrderStatus.Draft,
            CreatedBy = request.CreatedBy,
            Lines = PurchaseOrderLineBuilder.Build(request.Lines)
        };

        uow.PurchaseOrders.Add(order);
        await uow.SaveChangesAsync(ct);

        return Result<PurchaseOrderDto>.Success(OnboardingDtoFactory.ToDto(order), ApplicationConstants.MessageResponse.Created);
    }
}

public sealed record UpdatePurchaseOrderCommand(
    int Id,
    string VendorName,
    Guid? SupplierId,
    DateTime? OrderDate,
    string? Currency,
    string? Remarks,
    List<PurchaseOrderLineInput> Lines,
    string? UpdatedBy) : ICommand<Result<PurchaseOrderDto>>;

public sealed class UpdatePurchaseOrderCommandValidator : AbstractValidator<UpdatePurchaseOrderCommand>
{
    public UpdatePurchaseOrderCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.VendorName).NotEmpty().MaximumLength(250);
        RuleFor(x => x.Currency).MaximumLength(10);
        RuleFor(x => x.Remarks).MaximumLength(1000);
        RuleFor(x => x.Lines).NotEmpty().WithMessage("At least one line is required.");
        RuleForEach(x => x.Lines).SetValidator(new PurchaseOrderLineInputValidator());
    }
}

public sealed class UpdatePurchaseOrderCommandHandler(IUnitOfWork uow)
    : IRequestHandler<UpdatePurchaseOrderCommand, Result<PurchaseOrderDto>>
{
    public async Task<Result<PurchaseOrderDto>> Handle(UpdatePurchaseOrderCommand request, CancellationToken ct)
    {
        var order = await uow.PurchaseOrders.FindWithLinesAsync(request.Id, ct);
        if (order is null)
            return Result<PurchaseOrderDto>.Fail(ApplicationConstants.MessageResponse.NotFound, HttpStatus.NotFound);

        if (!order.CanBeEdited)
            return Result<PurchaseOrderDto>.Fail("Only a draft purchase order can be edited.");

        var profileError = await PurchaseOrderLineBuilder.ValidateProfilesAsync(uow, request.Lines, ct);
        if (profileError is not null) return Result<PurchaseOrderDto>.Fail(profileError);

        var categoryError = await PurchaseOrderLineBuilder.ValidateCategoriesAsync(uow, request.Lines, ct);
        if (categoryError is not null) return Result<PurchaseOrderDto>.Fail(categoryError);

        order.SupplierId = request.SupplierId;
        order.VendorName = request.VendorName.Trim();
        order.OrderDate = request.OrderDate ?? order.OrderDate;
        order.Currency = string.IsNullOrWhiteSpace(request.Currency) ? order.Currency : request.Currency.Trim().ToUpperInvariant();
        order.Remarks = request.Remarks;
        order.UpdatedAt = DateTime.Now;
        order.UpdatedBy = request.UpdatedBy;

        order.Lines.Clear();
        order.Lines.AddRange(PurchaseOrderLineBuilder.Build(request.Lines));

        await uow.SaveChangesAsync(ct);

        return Result<PurchaseOrderDto>.Success(OnboardingDtoFactory.ToDto(order), ApplicationConstants.MessageResponse.Updated);
    }
}

public sealed record ApprovePurchaseOrderCommand(int Id, string? ApprovedBy) : ICommand<Result<PurchaseOrderDto>>;

public sealed class ApprovePurchaseOrderCommandHandler(IUnitOfWork uow)
    : IRequestHandler<ApprovePurchaseOrderCommand, Result<PurchaseOrderDto>>
{
    public async Task<Result<PurchaseOrderDto>> Handle(ApprovePurchaseOrderCommand request, CancellationToken ct)
    {
        var order = await uow.PurchaseOrders.FindWithLinesAsync(request.Id, ct);
        if (order is null)
            return Result<PurchaseOrderDto>.Fail(ApplicationConstants.MessageResponse.NotFound, HttpStatus.NotFound);

        if (order.Status != PurchaseOrderStatus.Draft)
            return Result<PurchaseOrderDto>.Fail("Only a draft purchase order can be approved.");

        if (order.Lines.Count == 0)
            return Result<PurchaseOrderDto>.Fail("A purchase order without lines cannot be approved.");

        order.Approve(request.ApprovedBy);
        await uow.SaveChangesAsync(ct);

        return Result<PurchaseOrderDto>.Success(OnboardingDtoFactory.ToDto(order), "Purchase order approved successfully.");
    }
}

public sealed record CancelPurchaseOrderCommand(int Id, string? UpdatedBy) : ICommand<Result<PurchaseOrderDto>>;

public sealed class CancelPurchaseOrderCommandHandler(IUnitOfWork uow)
    : IRequestHandler<CancelPurchaseOrderCommand, Result<PurchaseOrderDto>>
{
    public async Task<Result<PurchaseOrderDto>> Handle(CancelPurchaseOrderCommand request, CancellationToken ct)
    {
        var order = await uow.PurchaseOrders.FindWithLinesAsync(request.Id, ct);
        if (order is null)
            return Result<PurchaseOrderDto>.Fail(ApplicationConstants.MessageResponse.NotFound, HttpStatus.NotFound);

        if (order.Status is not (PurchaseOrderStatus.Draft or PurchaseOrderStatus.Approved))
            return Result<PurchaseOrderDto>.Fail("Only a draft or approved purchase order without receipts can be cancelled.");

        var received = await uow.PurchaseOrders.GetReceivedQuantitiesAsync(order.Id, ct);
        if (received.Values.Sum() > 0)
            return Result<PurchaseOrderDto>.Fail("A purchase order that already has goods receipts cannot be cancelled.");

        order.Cancel(request.UpdatedBy);
        await uow.SaveChangesAsync(ct);

        return Result<PurchaseOrderDto>.Success(OnboardingDtoFactory.ToDto(order), "Purchase order cancelled successfully.");
    }
}
