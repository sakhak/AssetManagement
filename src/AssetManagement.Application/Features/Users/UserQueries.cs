using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Common.Messaging;
using AssetManagement.Application.Common.Models;
using AssetManagement.Application.Contracts;
using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Entities;
using MediatR;

namespace AssetManagement.Application.Features.Users;

public sealed record GetUsersQuery : IQuery<Result<List<User>>>;

public sealed class GetUsersQueryHandler(IUnitOfWork uow) : IRequestHandler<GetUsersQuery, Result<List<User>>>
{
    public async Task<Result<List<User>>> Handle(GetUsersQuery request, CancellationToken ct) =>
        Result<List<User>>.Success(await uow.Users.GetAllAsync(asNoTracking: false, ct), "success");
}

public sealed record GetUserByEmailQuery(string Email) : IQuery<User?>;

public sealed class GetUserByEmailQueryHandler(IUnitOfWork uow) : IRequestHandler<GetUserByEmailQuery, User?>
{
    public Task<User?> Handle(GetUserByEmailQuery request, CancellationToken ct) =>
        uow.Users.GetByMailAsync(request.Email, asNoTracking: true, ct);
}

public sealed record GetAllUserRolesQuery(string StaffRole) : IQuery<Result<UserRolesData>>;

public sealed class GetAllUserRolesQueryHandler(IUnitOfWork uow) : IRequestHandler<GetAllUserRolesQuery, Result<UserRolesData>>
{
    public async Task<Result<UserRolesData>> Handle(GetAllUserRolesQuery request, CancellationToken ct)
    {
        var data = new UserRolesData();

        if (request.StaffRole == RoleNames.Admin)
        {
            data.Users = await uow.Users.GetAllAsync(asNoTracking: true, ct);
            data.Roles = await uow.Roles.GetAllAsync(ct);
            data.UserRoles = await uow.UserRoles.GetAllAsync(ct);
        }
        else if (request.StaffRole is RoleNames.CrdAuthorizer or RoleNames.CrdInputter)
        {
            data.Users = await uow.Users.GetWithNonAdminRolesAsync(ct);
            data.Roles = await uow.Roles.GetNonAdminAsync(ct);
            data.UserRoles = await uow.UserRoles.GetNonAdminAsync(ct);
        }

        return Result<UserRolesData>.Success(data, "success");
    }
}
