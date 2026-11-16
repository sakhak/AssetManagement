using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.IntegrationTests.Support;

public static class ApiWebApplicationFactoryExtensions
{
    public static async Task SeedPermissionsAsync(this ApiWebApplicationFactory factory, string email, params string[] functionKeys)
    {
        await factory.SeedAsync(async db =>
        {
            if (await db.Users.AnyAsync(u => u.Mail == email)) return;

            var group = $"POLICY_{Guid.NewGuid():N}";
            var role = new Role { Id = 1000 + await db.Roles.CountAsync(), Name = $"TEST_{Guid.NewGuid():N}", Remark = "test" };
            var user = new User { Mail = email, StaffId = "000777", Active = "Y", BranchName = "Head Office" };

            db.Roles.Add(role);
            db.Users.Add(user);
            await db.SaveChangesAsync();

            db.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = role.Id });
            db.RolePolicyGroups.Add(new RolePolicyGroup { RoleName = role.Name, PlcGroupKey = group });
            foreach (var key in functionKeys)
                db.GroupAccessFunctions.Add(new GroupAccessFunction { FunctionKey = key, PlcGroupKey = group });
        });
    }
}
