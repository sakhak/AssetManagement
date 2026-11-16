using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Common.Messaging;
using AssetManagement.Application.Common.Models;
using AssetManagement.Application.Contracts;
using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Entities;
using MediatR;

namespace AssetManagement.Application.Features.StaffRoles;

public sealed record GetStaffRolesQuery : IQuery<Result<StaffRolesData>>;

public sealed class GetStaffRolesQueryHandler(IUnitOfWork uow) : IRequestHandler<GetStaffRolesQuery, Result<StaffRolesData>>
{
    public async Task<Result<StaffRolesData>> Handle(GetStaffRolesQuery request, CancellationToken ct) =>
        Result<StaffRolesData>.Success(new StaffRolesData
        {
            StaffRoles = await uow.StaffRoles.GetActiveAsync(ct),
            Roles = await uow.Roles.GetAllAsync(ct)
        }, "success");
}

public sealed record AddStaffRoleCommand(string StaffId, StaffRole StaffRole) : ICommand<Result<StaffRole>>;

public sealed class AddStaffRoleCommandHandler(IUnitOfWork uow) : IRequestHandler<AddStaffRoleCommand, Result<StaffRole>>
{
    public async Task<Result<StaffRole>> Handle(AddStaffRoleCommand request, CancellationToken ct)
    {
        var staffRole = request.StaffRole;
        staffRole.Id = await uow.StaffRoles.GetMaxIdAsync(ct) + 1;
        staffRole.CreatedDate = DateTime.Now;
        staffRole.CreatedBy = request.StaffId;
        staffRole.UpdatedDate = DateTime.Now;
        staffRole.UpdatedBy = request.StaffId;
        staffRole.Status = StatusCode.Active;

        uow.StaffRoles.Add(staffRole);
        await uow.SaveChangesAsync(ct);
        return Result<StaffRole>.Success(staffRole, "role saved");
    }
}

public sealed record DeleteStaffRolesCommand(string StaffId, List<StaffRole> StaffRoles) : ICommand<Result>;

public sealed class DeleteStaffRolesCommandHandler(IUnitOfWork uow) : IRequestHandler<DeleteStaffRolesCommand, Result>
{
    public async Task<Result> Handle(DeleteStaffRolesCommand request, CancellationToken ct)
    {
        foreach (var staffRole in request.StaffRoles)
        {
            staffRole.Status = StatusCode.Deleted;
            staffRole.UpdatedDate = DateTime.Now;
            staffRole.UpdatedBy = request.StaffId;
            uow.StaffRoles.Update(staffRole);
        }

        await uow.SaveChangesAsync(ct);
        return Result.Success("Roles deleted successfully");
    }
}

public sealed record UpdateStaffRoleCommand(string StaffId, StaffRole StaffRole) : ICommand<Result>;

public sealed class UpdateStaffRoleCommandHandler(IUnitOfWork uow) : IRequestHandler<UpdateStaffRoleCommand, Result>
{
    public async Task<Result> Handle(UpdateStaffRoleCommand request, CancellationToken ct)
    {
        var existing = await uow.StaffRoles.FindAsync(request.StaffRole.Id, ct);
        if (existing != null)
        {
            existing.RoleName = request.StaffRole.RoleName;
            existing.StaffPosition = request.StaffRole.StaffPosition;
            existing.UpdatedDate = DateTime.Now;
            existing.UpdatedBy = request.StaffId;
            await uow.SaveChangesAsync(ct);
        }

        return Result.Success("role saved");
    }
}
