using AssetManagement.Application.Features.Roles;
using AssetManagement.Application.Features.Users;
using AssetManagement.Domain.Entities;
using AssetManagement.UnitTests.Support;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.UnitTests.Application;

public class UserHandlerTests
{
    private static User NewUser(string mail = "a@x.com", string branch = "Head Office", string? post = "Clerk") => new()
    {
        Mail = mail, StaffId = "000001", BranchName = branch, PostTitle = post, EmpCategory = "Staff", FirstName = "A", LastName = "B"
    };

    [Fact]
    public async Task Upsert_NewHeadOfficeUser_GetsNormalRole()
    {
        var (db, uow) = TestDb.CreateUow();

        var result = await new UpsertUserCommandHandler(uow).Handle(new UpsertUserCommand(NewUser()), default);

        result.Succeeded.Should().BeTrue();
        var normalId = (await db.Roles.SingleAsync(r => r.Name == "NORMAL")).Id;
        (await db.UserRoles.SingleAsync()).RoleId.Should().Be(normalId);
        (await db.Users.SingleAsync()).Active.Should().Be("Y");
    }

    [Fact]
    public async Task Upsert_BranchUserWithoutMapping_IsRejected()
    {
        var (_, uow) = TestDb.CreateUow();

        var result = await new UpsertUserCommandHandler(uow).Handle(new UpsertUserCommand(NewUser(branch: "Takeo")), default);

        result.Succeeded.Should().BeFalse();
        result.Message.Should().Be("You are not a part of the system.");
    }

    [Fact]
    public async Task Upsert_UsesStaffRoleMapping_WhenPositionMatches()
    {
        var (db, uow) = TestDb.CreateUow();
        db.StaffRoles.Add(new StaffRole { Id = 1, StaffPosition = "Clerk", RoleName = "APPROVER", Status = "ACTIVE" });
        await db.SaveChangesAsync();

        await new UpsertUserCommandHandler(uow).Handle(new UpsertUserCommand(NewUser(branch: "Takeo")), default);

        var approverId = (await db.Roles.SingleAsync(r => r.Name == "APPROVER")).Id;
        (await db.UserRoles.SingleAsync()).RoleId.Should().Be(approverId);
    }

    [Fact]
    public async Task Upsert_SpecialUser_IsLeftUntouched()
    {
        var (db, uow) = TestDb.CreateUow();
        db.Users.Add(new User { Mail = "a@x.com", SpecialUser = "Y", FirstName = "Keep" });
        await db.SaveChangesAsync();

        var result = await new UpsertUserCommandHandler(uow).Handle(new UpsertUserCommand(NewUser()), default);

        result.Succeeded.Should().BeTrue();
        (await db.Users.SingleAsync()).FirstName.Should().Be("Keep");
        (await db.UserRoles.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task UpdateUserRole_ReplacesExistingRole()
    {
        var (db, uow) = TestDb.CreateUow();
        db.Users.Add(new User { Id = 10, Mail = "a@x.com" });
        db.UserRoles.Add(new UserRole { UserId = 10, RoleId = 4 });
        await db.SaveChangesAsync();

        var result = await new UpdateUserRoleCommandHandler(uow).Handle(new UpdateUserRoleCommand(10, 2), default);

        result.Succeeded.Should().BeTrue();
        (await db.UserRoles.SingleAsync()).RoleId.Should().Be(2);
    }

    [Fact]
    public async Task UpdateUserRole_SameRole_Fails()
    {
        var (db, uow) = TestDb.CreateUow();
        db.Users.Add(new User { Id = 10, Mail = "a@x.com" });
        db.UserRoles.Add(new UserRole { UserId = 10, RoleId = 4 });
        await db.SaveChangesAsync();

        var result = await new UpdateUserRoleCommandHandler(uow).Handle(new UpdateUserRoleCommand(10, 4), default);

        result.Message.Should().Be("User already has this role.");
    }

    [Fact]
    public async Task UpdateUserRole_UnknownRole_Fails()
    {
        var (_, uow) = TestDb.CreateUow();

        var result = await new UpdateUserRoleCommandHandler(uow).Handle(new UpdateUserRoleCommand(1, 999), default);

        result.Succeeded.Should().BeFalse();
    }

    [Fact]
    public async Task AddRole_RejectsDuplicateName_AndAssignsNextId()
    {
        var (db, uow) = TestDb.CreateUow();
        var handler = new AddRoleCommandHandler(uow);

        var duplicate = await handler.Handle(new AddRoleCommand("ADMIN", "x"), default);
        var created = await handler.Handle(new AddRoleCommand("AUDITOR", "audit"), default);

        duplicate.Succeeded.Should().BeFalse();
        created.Data.Id.Should().Be(6);
        (await db.Roles.CountAsync()).Should().Be(6);
    }
}
