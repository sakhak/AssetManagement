using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Abstractions.Services;
using AssetManagement.Application.Common.Constants;
using AssetManagement.Application.Common.Messaging;
using AssetManagement.Application.Common.Models;
using AssetManagement.Application.Contracts.Onboarding;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Enums;
using FluentValidation;
using MediatR;

namespace AssetManagement.Application.Features.Onboarding;

public sealed class GoodsReceiptLineInput
{
    public int PurchaseOrderLineId { get; set; }
    public int QuantityReceived { get; set; }
}

public sealed record GetGoodsReceiptsPagedQuery(string? Search, int? PurchaseOrderId, int PageNumber, int PageSize)
    : IQuery<PaginatedResult<GoodsReceiptDto>>;

public sealed class GetGoodsReceiptsPagedQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetGoodsReceiptsPagedQuery, PaginatedResult<GoodsReceiptDto>>
{
    public async Task<PaginatedResult<GoodsReceiptDto>> Handle(GetGoodsReceiptsPagedQuery request, CancellationToken ct)
    {
        var (items, total) = await uow.GoodsReceipts.GetPagedAsync(
            request.Search, request.PurchaseOrderId, request.PageNumber, request.PageSize, ct);

        var tagged = await uow.GoodsReceipts.GetTaggedCountsAsync(items.SelectMany(r => r.Lines).Select(l => l.Id).ToList(), ct);

        return PaginatedResult<GoodsReceiptDto>.Success(
            items.Select(r => OnboardingDtoFactory.ToDto(r, tagged)).ToList(), total, request.PageNumber, request.PageSize);
    }
}

public sealed record GetGoodsReceiptByIdQuery(int Id) : IQuery<Result<GoodsReceiptDto>>;

public sealed class GetGoodsReceiptByIdQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetGoodsReceiptByIdQuery, Result<GoodsReceiptDto>>
{
    public async Task<Result<GoodsReceiptDto>> Handle(GetGoodsReceiptByIdQuery request, CancellationToken ct)
    {
        var receipt = await uow.GoodsReceipts.FindWithLinesAsync(request.Id, ct);
        if (receipt is null)
            return Result<GoodsReceiptDto>.Fail(ApplicationConstants.MessageResponse.NotFound, HttpStatus.NotFound);

        var tagged = await uow.GoodsReceipts.GetTaggedCountsAsync(receipt.Lines.Select(l => l.Id).ToList(), ct);
        return Result<GoodsReceiptDto>.Success(OnboardingDtoFactory.ToDto(receipt, tagged), ApplicationConstants.MessageResponse.Got);
    }
}

public sealed record CreateGoodsReceiptCommand(
    int PurchaseOrderId,
    DateTime? ReceivedDate,
    string? ReceivedBy,
    string? Remarks,
    List<GoodsReceiptLineInput> Lines,
    string? CreatedBy) : ICommand<Result<GoodsReceiptDto>>;

public sealed class CreateGoodsReceiptCommandValidator : AbstractValidator<CreateGoodsReceiptCommand>
{
    public CreateGoodsReceiptCommandValidator()
    {
        RuleFor(x => x.PurchaseOrderId).GreaterThan(0);
        RuleFor(x => x.ReceivedBy).MaximumLength(100);
        RuleFor(x => x.Remarks).MaximumLength(1000);
        RuleFor(x => x.Lines).NotEmpty().WithMessage("At least one line is required.");
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.PurchaseOrderLineId).GreaterThan(0);
            line.RuleFor(l => l.QuantityReceived).GreaterThan(0);
        });
        RuleFor(x => x.Lines)
            .Must(lines => lines.Select(l => l.PurchaseOrderLineId).Distinct().Count() == lines.Count)
            .WithMessage("A purchase order line can only appear once per goods receipt.");
    }
}

public sealed class CreateGoodsReceiptCommandHandler(IUnitOfWork uow, IDocumentNumberGenerator numbers)
    : IRequestHandler<CreateGoodsReceiptCommand, Result<GoodsReceiptDto>>
{
    public async Task<Result<GoodsReceiptDto>> Handle(CreateGoodsReceiptCommand request, CancellationToken ct)
    {
        var order = await uow.PurchaseOrders.FindWithLinesAsync(request.PurchaseOrderId, ct);
        if (order is null)
            return Result<GoodsReceiptDto>.Fail("Purchase order not found.", HttpStatus.NotFound);

        if (!order.CanReceive)
            return Result<GoodsReceiptDto>.Fail("Goods can only be received against an approved purchase order.");

        var received = await uow.PurchaseOrders.GetReceivedQuantitiesAsync(order.Id, ct);

        foreach (var input in request.Lines)
        {
            var poLine = order.Lines.FirstOrDefault(l => l.Id == input.PurchaseOrderLineId);
            if (poLine is null)
                return Result<GoodsReceiptDto>.Fail($"Line {input.PurchaseOrderLineId} does not belong to this purchase order.");

            var remaining = poLine.Quantity - received.GetValueOrDefault(poLine.Id);
            if (input.QuantityReceived > remaining)
                return Result<GoodsReceiptDto>.Fail(
                    $"Line {poLine.LineNo} ({poLine.Description}): only {remaining} unit(s) remaining, cannot receive {input.QuantityReceived}.");
        }

        var receipt = new GoodsReceipt
        {
            GrnNumber = await numbers.NextGoodsReceiptNumberAsync(ct),
            PurchaseOrderId = order.Id,
            PurchaseOrder = order,
            ReceivedDate = request.ReceivedDate ?? DateTime.Now,
            ReceivedBy = request.ReceivedBy,
            Remarks = request.Remarks,
            CreatedBy = request.CreatedBy,
            Lines = request.Lines.Select(l => new GoodsReceiptLine
            {
                PurchaseOrderLineId = l.PurchaseOrderLineId,
                QuantityReceived = l.QuantityReceived
            }).ToList()
        };

        uow.GoodsReceipts.Add(receipt);

        foreach (var input in request.Lines)
            received[input.PurchaseOrderLineId] = received.GetValueOrDefault(input.PurchaseOrderLineId) + input.QuantityReceived;

        order.RefreshReceiptStatus(received);

        await uow.SaveChangesAsync(ct);

        foreach (var line in receipt.Lines)
            line.PurchaseOrderLine = order.Lines.First(l => l.Id == line.PurchaseOrderLineId);

        return Result<GoodsReceiptDto>.Success(
            OnboardingDtoFactory.ToDto(receipt, new Dictionary<int, int>()), ApplicationConstants.MessageResponse.Created);
    }
}
