using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Contracts;

public class UserRolesData
{
    public List<Role> Roles { get; set; } = [];
    public List<User> Users { get; set; } = [];
    public List<UserRole> UserRoles { get; set; } = [];
}

public class StaffRolesData
{
    public List<StaffRole> StaffRoles { get; set; } = [];
    public List<Role> Roles { get; set; } = [];
}

public class CategoryRolesData
{
    public List<EmpCategoryRole> CategoryRoles { get; set; } = [];
    public List<Role> Roles { get; set; } = [];
}
