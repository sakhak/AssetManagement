using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Common.Messaging;
using AssetManagement.Application.Common.Models;
using AssetManagement.Application.Contracts;
using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Entities;
using MediatR;

namespace AssetManagement.Application.Features.Users;

public sealed record UpsertUserCommand(User User) : ICommand<Result>;

public sealed class UpsertUserCommandHandler(IUnitOfWork uow) : IRequestHandler<UpsertUserCommand, Result>
{
    public async Task<Result> Handle(UpsertUserCommand request, CancellationToken ct)
    {
        var user = request.User;
        var userId = 0;

        var existing = await uow.Users.GetByMailAsync(user.Mail!, asNoTracking: true, ct);

        if (existing is not null)
        {
            if (existing.SpecialUser == "Y") return Result.Success("success");

            userId = existing.Id;
            existing.StaffId = user.StaffId?.Trim();
            existing.BranchCode = user.BranchCode?.Trim();
            existing.BranchName = user.BranchName?.Trim();
            existing.Courtesy = user.Courtesy?.Trim();
            existing.FirstName = user.FirstName?.Trim();
            existing.LastName = user.LastName?.Trim();
            existing.KhmerName = user.KhmerName?.Trim();
            existing.Gender = user.Gender?.Trim();
            existing.PostTitle = user.PostTitle?.Trim();
            existing.Department = user.Department?.Trim();
            existing.DisplayName = user.DisplayName?.Trim();
            existing.Username = user.Username?.Trim();
            existing.Mail = user.Mail?.Trim();
            existing.Mobile = user.Mobile?.Trim();
            existing.MaterialStatus = user.MaterialStatus?.Trim();
            existing.DateJoin = user.DateJoin?.Trim();
            existing.LastLogin = DateTime.Now;
            existing.DateResigned = user.DateResigned;
            existing.EmpCategory = user.EmpCategory?.Trim();
            if (user.DateResigned != null && user.DateResigned <= DateTime.Today)
                existing.Active = "N";

            uow.Users.Update(existing);
            await uow.SaveChangesAsync(ct);
        }
        else
        {
            if (user.DateResigned == null)
                user.Active = "Y";
            else if (user.DateResigned <= DateTime.Today)
                user.Active = "N";

            user.SpecialUser = "N";
            user.Createdate = DateTime.Now;
            user.LastLogin = DateTime.Now;

            uow.Users.Add(user);
            await uow.SaveChangesAsync(ct);

            var created = await uow.Users.GetByMailAsync(user.Mail!, asNoTracking: true, ct);
            if (created != null) userId = created.Id;
        }

        if (userId == 0) return Result.Fail("user invalid");

        var currentRole = await uow.UserRoles.GetFirstByUserAsync(userId, ct);
        if (currentRole != null)
        {
            uow.UserRoles.Remove(currentRole);
            await uow.SaveChangesAsync(ct);
        }

        var assigned = false;
        var proxy = await uow.ProxyDelegations.GetActiveAsync(user.StaffId, DateTime.Now.Date, ct);
        var proxyRoleName = proxy?.DelegatedRole;

        if (!string.IsNullOrEmpty(proxyRoleName))
        {
            var proxyRoleId = await uow.Roles.GetIdByNameAsync(proxyRoleName, ct);
            if (proxyRoleId != 0)
            {
                uow.UserRoles.Add(new UserRole { UserId = userId, RoleId = proxyRoleId });
                assigned = true;
            }
        }
        else
        {
            var roleName = await uow.StaffRoles.GetRoleNameByPositionAsync(user.PostTitle, ct);

            if (!string.IsNullOrEmpty(roleName))
            {
                var roleId = await uow.Roles.GetIdByNameAsync(roleName, ct);
                if (roleId != 0)
                {
                    uow.UserRoles.Add(new UserRole { UserId = userId, RoleId = roleId });
                    assigned = true;
                }
            }
            else
            {
                var roleCategory = await uow.CategoryRoles.GetRoleNameByCategoryAsync(user.EmpCategory, ct);

                if (!string.IsNullOrEmpty(roleCategory))
                {
                    var roleId = await uow.Roles.GetIdByNameAsync(roleCategory, ct);
                    if (roleId != 0)
                    {
                        uow.UserRoles.Add(new UserRole { UserId = userId, RoleId = roleId });
                        assigned = true;
                    }
                }
            }
        }

        if (!assigned)
        {
            if (user.BranchName != "Head Office")
                return Result.Fail("You are not a part of the system.");

            var normal = await uow.Roles.GetByNameAsync(RoleNames.Normal, ct);
            if (normal != null)
                uow.UserRoles.Add(new UserRole { UserId = userId, RoleId = normal.Id });
        }

        await uow.SaveChangesAsync(ct);
        return Result.Success("user saved");
    }
}

public sealed record UpdateUserCommand(User User) : ICommand<Result>;

public sealed class UpdateUserCommandHandler(IUnitOfWork uow) : IRequestHandler<UpdateUserCommand, Result>
{
    public async Task<Result> Handle(UpdateUserCommand request, CancellationToken ct)
    {
        var existing = await uow.Users.FindAsync(request.User.Id, ct);
        if (existing == null) return Result.Fail("User not found");

        existing.BranchCode = request.User.BranchCode;
        existing.StaffId = request.User.StaffId;
        existing.BranchName = request.User.BranchName;
        existing.MaterialStatus = request.User.MaterialStatus;
        existing.Mobile = request.User.Mobile;
        existing.Active = request.User.Active;
        existing.Updatedate = DateTime.Now;

        uow.Users.Update(existing);
        await uow.SaveChangesAsync(ct);
        return Result.Success("User updated");
    }
}

public sealed record UpdateUserRoleCommand(int UserId, int RoleId) : ICommand<Result>;

public sealed class UpdateUserRoleCommandHandler(IUnitOfWork uow) : IRequestHandler<UpdateUserRoleCommand, Result>
{
    public async Task<Result> Handle(UpdateUserRoleCommand request, CancellationToken ct)
    {
        var role = await uow.Roles.FindAsync(request.RoleId, ct);
        if (role == null) return Result.Fail($"Role with Id {request.RoleId} does not exist.");

        var existing = await uow.UserRoles.GetFirstByUserAsync(request.UserId, ct);
        if (existing != null)
        {
            if (existing.RoleId == request.RoleId) return Result.Fail("User already has this role.");

            uow.UserRoles.Remove(existing);
            await uow.SaveChangesAsync(ct);
        }

        uow.UserRoles.Add(new UserRole { UserId = request.UserId, RoleId = request.RoleId });
        await uow.SaveChangesAsync(ct);

        return Result.Success("Success");
    }
}

public sealed record RemoveUserRolesCommand(List<UserRole> UserRoles) : ICommand<Result>;

public sealed class RemoveUserRolesCommandHandler(IUnitOfWork uow) : IRequestHandler<RemoveUserRolesCommand, Result>
{
    public async Task<Result> Handle(RemoveUserRolesCommand request, CancellationToken ct)
    {
        uow.UserRoles.RemoveRange(request.UserRoles);
        await uow.SaveChangesAsync(ct);
        return Result.Success("User roles removed");
    }
}

public sealed record UpdateUserStatusCommand(UserStatusViewModel Status) : ICommand<Result>;

public sealed class UpdateUserStatusCommandHandler(IUnitOfWork uow) : IRequestHandler<UpdateUserStatusCommand, Result>
{
    public async Task<Result> Handle(UpdateUserStatusCommand request, CancellationToken ct)
    {
        var user = await uow.Users.FindAsync(request.Status.Id, ct);
        if (user == null) return Result.Fail("User Not found");

        user.SpecialUser = request.Status.SpecialUser;
        user.Active = request.Status.AccountStatus;
        user.Remark = request.Status.Remark;
        user.Updatedate = DateTime.Now;

        uow.Users.Update(user);
        await uow.SaveChangesAsync(ct);
        return Result.Success("Success");
    }
}
