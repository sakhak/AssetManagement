using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Common.Messaging;
using AssetManagement.Application.Common.Models;
using AssetManagement.Domain.Entities;
using FluentValidation;
using MediatR;

namespace AssetManagement.Application.Features.Roles;

public sealed record GetRolesQuery : IQuery<Result<List<Role>>>;

public sealed class GetRolesQueryHandler(IUnitOfWork uow) : IRequestHandler<GetRolesQuery, Result<List<Role>>>
{
    public async Task<Result<List<Role>>> Handle(GetRolesQuery request, CancellationToken ct) =>
        Result<List<Role>>.Success(await uow.Roles.GetAllOrderedAsync(ct), "success");
}

public sealed record AddRoleCommand(string Name, string Remark) : ICommand<Result<Role>>;

public sealed class AddRoleCommandValidator : AbstractValidator<AddRoleCommand>
{
    public AddRoleCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(255);
        RuleFor(x => x.Remark).MaximumLength(255);
    }
}

public sealed class AddRoleCommandHandler(IUnitOfWork uow) : IRequestHandler<AddRoleCommand, Result<Role>>
{
    public async Task<Result<Role>> Handle(AddRoleCommand request, CancellationToken ct)
    {
        if (await uow.Roles.ExistsByNameAsync(request.Name, ct))
            return Result<Role>.Fail($"The role name: {request.Name} already exist!");

        var role = new Role
        {
            Id = await uow.Roles.GetMaxIdAsync(ct) + 1,
            Name = request.Name,
            Remark = request.Remark
        };

        uow.Roles.Add(role);
        await uow.SaveChangesAsync(ct);
        return Result<Role>.Success(role, "role saved");
    }
}

public sealed record UpdateRoleCommand(int Id, string Name, string Remark) : ICommand<Result>;

public sealed class UpdateRoleCommandHandler(IUnitOfWork uow) : IRequestHandler<UpdateRoleCommand, Result>
{
    public async Task<Result> Handle(UpdateRoleCommand request, CancellationToken ct)
    {
        var role = await uow.Roles.FindAsync(request.Id, ct);
        if (role != null)
        {
            role.Name = request.Name;
            role.Remark = request.Remark;
            await uow.SaveChangesAsync(ct);
        }

        return Result.Success("role saved");
    }
}

public sealed record DeleteRolesCommand(List<Role> Roles) : ICommand<Result>;

public sealed class DeleteRolesCommandHandler(IUnitOfWork uow) : IRequestHandler<DeleteRolesCommand, Result>
{
    public async Task<Result> Handle(DeleteRolesCommand request, CancellationToken ct)
    {
        uow.Roles.RemoveRange(request.Roles);
        await uow.SaveChangesAsync(ct);
        return Result.Success("Roles deleted successfully");
    }
}
