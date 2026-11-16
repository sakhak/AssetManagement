using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Common.Messaging;
using AssetManagement.Application.Common.Models;
using AssetManagement.Application.Contracts;
using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Entities;
using MediatR;

namespace AssetManagement.Application.Features.CategoryRoles;

public sealed record GetCategoryRolesQuery : IQuery<Result<CategoryRolesData>>;

public sealed class GetCategoryRolesQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetCategoryRolesQuery, Result<CategoryRolesData>>
{
    public async Task<Result<CategoryRolesData>> Handle(GetCategoryRolesQuery request, CancellationToken ct) =>
        Result<CategoryRolesData>.Success(new CategoryRolesData
        {
            CategoryRoles = await uow.CategoryRoles.GetActiveAsync(ct),
            Roles = await uow.Roles.GetAllAsync(ct)
        }, "Success");
}

public sealed record UpdateCategoryRoleCommand(string StaffId, EmpCategoryRole CategoryRole) : ICommand<Result>;

public sealed class UpdateCategoryRoleCommandHandler(IUnitOfWork uow) : IRequestHandler<UpdateCategoryRoleCommand, Result>
{
    public async Task<Result> Handle(UpdateCategoryRoleCommand request, CancellationToken ct)
    {
        var existing = await uow.CategoryRoles.FindAsync(request.CategoryRole.Id, ct);
        if (existing == null) return Result.Fail("Category Role not found");

        existing.RoleName = request.CategoryRole.RoleName;
        existing.EmpCategory = request.CategoryRole.EmpCategory;
        existing.UpdatedBy = request.StaffId;
        existing.UpdatedDate = DateTime.Now;

        uow.CategoryRoles.Update(existing);
        await uow.SaveChangesAsync(ct);
        return Result.Success("Success");
    }
}

public sealed record AddCategoryRoleCommand(string StaffId, EmpCategoryRole CategoryRole) : ICommand<Result<EmpCategoryRole>>;

public sealed class AddCategoryRoleCommandHandler(IUnitOfWork uow)
    : IRequestHandler<AddCategoryRoleCommand, Result<EmpCategoryRole>>
{
    public async Task<Result<EmpCategoryRole>> Handle(AddCategoryRoleCommand request, CancellationToken ct)
    {
        var category = request.CategoryRole;
        category.Id = await uow.CategoryRoles.GetMaxIdAsync(ct) + 1;
        category.CreatedDate = DateTime.Now;
        category.CreatedBy = request.StaffId;
        category.UpdatedDate = DateTime.Now;
        category.UpdatedBy = request.StaffId;
        category.Status = StatusCode.Active;

        uow.CategoryRoles.Add(category);
        await uow.SaveChangesAsync(ct);
        return Result<EmpCategoryRole>.Success(category, "Success");
    }
}

public sealed record DeleteCategoryRolesCommand(string StaffId, List<EmpCategoryRole> CategoryRoles) : ICommand<Result>;

public sealed class DeleteCategoryRolesCommandHandler(IUnitOfWork uow) : IRequestHandler<DeleteCategoryRolesCommand, Result>
{
    public async Task<Result> Handle(DeleteCategoryRolesCommand request, CancellationToken ct)
    {
        foreach (var category in request.CategoryRoles)
        {
            category.Status = StatusCode.Deleted;
            category.UpdatedBy = request.StaffId;
            category.UpdatedDate = DateTime.Now;
            uow.CategoryRoles.Update(category);
        }

        await uow.SaveChangesAsync(ct);
        return Result.Success("Category Role deleted successfully");
    }
}
