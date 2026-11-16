using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Common.Constants;
using AssetManagement.Application.Common.Messaging;
using AssetManagement.Application.Common.Models;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Enums;
using FluentValidation;
using MediatR;

namespace AssetManagement.Application.Features.Suppliers;

public sealed record GetSuppliersPagedQuery(string? Search, BaseStatus? Status, int PageNumber, int PageSize)
    : IQuery<PaginatedResult<Supplier>>;

public sealed class GetSuppliersPagedQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetSuppliersPagedQuery, PaginatedResult<Supplier>>
{
    public async Task<PaginatedResult<Supplier>> Handle(GetSuppliersPagedQuery request, CancellationToken ct)
    {
        var (items, total) = await uow.Suppliers.GetPagedAsync(request.Search, request.Status, request.PageNumber, request.PageSize, ct);
        return PaginatedResult<Supplier>.Success(items, total, request.PageNumber, request.PageSize);
    }
}

public sealed record GetSupplierCountsQuery : IQuery<SupplierCounts>;

public sealed class GetSupplierCountsQueryHandler(IUnitOfWork uow) : IRequestHandler<GetSupplierCountsQuery, SupplierCounts>
{
    public Task<SupplierCounts> Handle(GetSupplierCountsQuery request, CancellationToken ct) => uow.Suppliers.GetCountsAsync(ct);
}

public sealed record GetActiveSuppliersQuery : IQuery<List<Supplier>>;

public sealed class GetActiveSuppliersQueryHandler(IUnitOfWork uow) : IRequestHandler<GetActiveSuppliersQuery, List<Supplier>>
{
    public Task<List<Supplier>> Handle(GetActiveSuppliersQuery request, CancellationToken ct) => uow.Suppliers.GetActiveAsync(ct);
}

public sealed record GetSupplierByIdQuery(Guid Id) : IQuery<Result<Supplier>>;

public sealed class GetSupplierByIdQueryHandler(IUnitOfWork uow) : IRequestHandler<GetSupplierByIdQuery, Result<Supplier>>
{
    public async Task<Result<Supplier>> Handle(GetSupplierByIdQuery request, CancellationToken ct)
    {
        var supplier = await uow.Suppliers.FindAsync(request.Id, ct);
        return supplier is null || supplier.Status == BaseStatus.Deleted
            ? Result<Supplier>.NotFound(ApplicationConstants.MessageResponse.NotFound)
            : Result<Supplier>.Success(supplier, ApplicationConstants.MessageResponse.Got);
    }
}

public sealed record SupplierInput(
    string FullName,
    string? ContactPerson,
    string AddressLine1,
    string? AddressLine2,
    string? PhoneNumber,
    string? Email,
    string? Description);

public sealed class SupplierInputValidator : AbstractValidator<SupplierInput>
{
    public SupplierInputValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(250);
        RuleFor(x => x.ContactPerson).MaximumLength(250);
        RuleFor(x => x.AddressLine1).NotEmpty().MaximumLength(500);
        RuleFor(x => x.AddressLine2).MaximumLength(500);
        RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(30);
        RuleFor(x => x.Email).MaximumLength(250).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Description).MaximumLength(500);
    }
}

internal static class SupplierMapper
{
    public static void Apply(this Supplier supplier, SupplierInput input)
    {
        supplier.FullName = input.FullName.Trim();
        supplier.ContactPerson = Clean(input.ContactPerson);
        supplier.AddressLine1 = input.AddressLine1.Trim();
        supplier.AddressLine2 = Clean(input.AddressLine2);
        supplier.PhoneNumber = Clean(input.PhoneNumber);
        supplier.Email = Clean(input.Email);
        supplier.Description = Clean(input.Description);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed record CreateSupplierCommand(SupplierInput Input, string? CreatedBy) : ICommand<Result<Supplier>>;

public sealed class CreateSupplierCommandValidator : AbstractValidator<CreateSupplierCommand>
{
    public CreateSupplierCommandValidator() => RuleFor(x => x.Input).SetValidator(new SupplierInputValidator());
}

public sealed class CreateSupplierCommandHandler(IUnitOfWork uow) : IRequestHandler<CreateSupplierCommand, Result<Supplier>>
{
    public async Task<Result<Supplier>> Handle(CreateSupplierCommand request, CancellationToken ct)
    {
        if (await uow.Suppliers.ExistsAsync(request.Input.FullName, request.Input.PhoneNumber, null, ct))
            return Result<Supplier>.Fail(ApplicationConstants.MessageResponse.Exists);

        var supplier = new Supplier { Status = BaseStatus.Active, CreatedBy = request.CreatedBy, CreatedOn = DateTime.Now };
        supplier.Apply(request.Input);

        uow.Suppliers.Add(supplier);
        await uow.SaveChangesAsync(ct);

        return Result<Supplier>.Success(supplier, ApplicationConstants.MessageResponse.Created, HttpStatus.Created);
    }
}

public sealed record UpdateSupplierCommand(Guid Id, SupplierInput Input, bool Active, string? ModifiedBy) : ICommand<Result<Supplier>>;

public sealed class UpdateSupplierCommandValidator : AbstractValidator<UpdateSupplierCommand>
{
    public UpdateSupplierCommandValidator() => RuleFor(x => x.Input).SetValidator(new SupplierInputValidator());
}

public sealed class UpdateSupplierCommandHandler(IUnitOfWork uow) : IRequestHandler<UpdateSupplierCommand, Result<Supplier>>
{
    public async Task<Result<Supplier>> Handle(UpdateSupplierCommand request, CancellationToken ct)
    {
        var supplier = await uow.Suppliers.FindAsync(request.Id, ct);
        if (supplier is null || supplier.Status == BaseStatus.Deleted)
            return Result<Supplier>.NotFound(ApplicationConstants.MessageResponse.NotFound);

        if (await uow.Suppliers.ExistsAsync(request.Input.FullName, request.Input.PhoneNumber, request.Id, ct))
            return Result<Supplier>.Fail(ApplicationConstants.MessageResponse.Exists);

        supplier.Apply(request.Input);
        supplier.Status = request.Active ? BaseStatus.Active : BaseStatus.Inactive;
        supplier.ModifiedBy = request.ModifiedBy;
        supplier.ModifiedOn = DateTime.Now;

        await uow.SaveChangesAsync(ct);
        return Result<Supplier>.Success(supplier, ApplicationConstants.MessageResponse.Updated);
    }
}

public sealed record SetSupplierStatusCommand(Guid Id, bool Active, string? ModifiedBy) : ICommand<Result<Supplier>>;

public sealed class SetSupplierStatusCommandHandler(IUnitOfWork uow) : IRequestHandler<SetSupplierStatusCommand, Result<Supplier>>
{
    public async Task<Result<Supplier>> Handle(SetSupplierStatusCommand request, CancellationToken ct)
    {
        var supplier = await uow.Suppliers.FindAsync(request.Id, ct);
        if (supplier is null || supplier.Status == BaseStatus.Deleted)
            return Result<Supplier>.NotFound(ApplicationConstants.MessageResponse.NotFound);

        supplier.Status = request.Active ? BaseStatus.Active : BaseStatus.Inactive;
        supplier.ModifiedBy = request.ModifiedBy;
        supplier.ModifiedOn = DateTime.Now;

        await uow.SaveChangesAsync(ct);
        return Result<Supplier>.Success(supplier, ApplicationConstants.MessageResponse.Updated);
    }
}
