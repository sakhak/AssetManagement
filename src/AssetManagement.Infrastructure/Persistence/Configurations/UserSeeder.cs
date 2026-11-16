using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AssetManagement.Infrastructure.Persistence.Configurations;
public class UserSeeder : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Mail).IsFixedLength();
        builder.Property(e => e.Password).IsFixedLength();
        builder.Property(e => e.Username).IsFixedLength();

        // builder.HasData(
        //     new User
        //     {
        //         Id = 1,
        //         Branchcode = "800",
        //         Branchname = "Head Office",
        //         Branchnamekh = "Head Office",
        //         Username = "admin",
        //         Password = new PasswordHasher<User>().HashPassword(new User(), "admin@123"),
        //         Mail = "",
        //         Role = "admin"
        //     },
        //     new User
        //     {
        //         Id = 2,
        //         Branchcode = "838",
        //         Branchname = "Takeo Provincial Branch",
        //         Branchnamekh = "សាខា ​ខេត្តតាកែវ",
        //         Username = "takeo",
        //         Password = new PasswordHasher<User>().HashPassword(new User(), "takeo@123"),
        //         Mail = "",
        //         Role = "active"
        //     },
        //     new User
        //     {
        //         Id = 3,
        //         Branchcode = "809",
        //         Branchname = "Battambong Provincial Branch",
        //         Branchnamekh = "សាខា ​ខេត្តបាត់ដំបង",
        //         Username = "battambong",
        //         Password = new PasswordHasher<User>().HashPassword(new User(), "battambong@123"),
        //         Mail = "",
        //         Role = "active"
        //     },
        //     new User
        //     {
        //         Id = 4,
        //         Branchcode = "800",
        //         Branchname = "Credit Department",
        //         Branchnamekh = "Credit Department",
        //         Username = "credit1",
        //         Password = new PasswordHasher<User>().HashPassword(new User(), "credit1@123"),
        //         Mail = "",
        //         Role = "active"
        //     },
        //     new User
        //     {
        //         Id = 5,
        //         Branchcode = "800",
        //         Branchname = "Credit Department",
        //         Branchnamekh = "Credit Department",
        //         Username = "credit2",
        //         Password = new PasswordHasher<User>().HashPassword(new User(), "credit2@123"),
        //         Mail = "",
        //         Role = "active"
        //     },
        //     new User
        //     {
        //         Id = 6,
        //         Branchcode = "800",
        //         Branchname = "IT Department",
        //         Branchnamekh = "IT Department",
        //         Username = "itdept",
        //         Password = new PasswordHasher<User>().HashPassword(new User(), "itdept@123"),
        //         Mail = "",
        //         Role = "active"
        //     }
        // );
    }
}
