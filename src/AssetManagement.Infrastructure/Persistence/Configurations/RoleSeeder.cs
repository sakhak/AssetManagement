using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetManagement.Infrastructure.Persistence.Configurations;
public class RoleSeeder : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.HasData(
            new Role
            {
                Id = 1,
                Name = "ADMIN",
                Remark = "ADMIN"
            },
            new Role
            {
                Id = 2,
                Name = "APPROVER",
                Remark = "APPROVER"
            },
            new Role
            {
                Id = 3,
                Name = "REQUESTER",
                Remark = "REQUESTER"
            },
            new Role
            {
                Id = 4,
                Name = "NORMAL",
                Remark = "NORMAL"
            },
            new Role
            {
                Id = 5,
                Name = "BRANCH",
                Remark = "BRANCH"
            }
        );
    }
}
