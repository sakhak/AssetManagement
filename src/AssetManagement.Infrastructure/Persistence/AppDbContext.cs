using AssetManagement.Infrastructure.Persistence.Configurations;
using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Persistence;
public partial class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Asset> Assets { get; set; }
    public DbSet<Search> Searchs { get; set; }
    public DbSet<FileStorage> FileStorages { get; set; }
    public DbSet<AssetMovement> AssetMovements { get; set; }
    public DbSet<RepairRecord> RepairRecords { get; set; }
    public DbSet<DisposalRecord> DisposalRecords { get; set; }
    public virtual DbSet<User> Users { get; set; }
    public virtual DbSet<Branch> Branches { get; set; }
    public virtual DbSet<Role> Roles { get; set; }
    public virtual DbSet<UserRole> UserRoles { get; set; }
    public virtual DbSet<StaffRole> StaffRoles { get; set; }
    public virtual DbSet<ProxyDelegation> ProxyDelegations { get; set; }
    public virtual DbSet<EmpCategoryRole> EmpCategoryRoles { get; set; }
    public virtual DbSet<PolicyGroup> PolicyGroups { get; set; }
    public virtual DbSet<FunctionKeys> FunctionKeys { get; set; }
    public virtual DbSet<GroupAccessFunction> GroupAccessFunctions { get; set; }
    public virtual DbSet<RolePolicyGroup> RolePolicyGroups { get; set; }
    public virtual DbSet<Supplier> Supplier { get; set; }
    public virtual DbSet<SystemLog> SystemLogs { get; set; }
    public virtual DbSet<Setting> Setting { get; set; }
    public virtual DbSet<SettingType> SettingType { get; set; }
    public DbSet<AssetCategory> AssetCategories { get; set; }
    public DbSet<IdempotencyRecord> IdempotencyRecords { get; set; }
    public DbSet<MaintenanceSchedule> MaintenanceSchedules { get; set; }
    public DbSet<MaintenanceRecord> MaintenanceRecords { get; set; }
    public DbSet<DepreciationProfile> DepreciationProfiles { get; set; }
    public DbSet<PurchaseOrder> PurchaseOrders { get; set; }
    public DbSet<PurchaseOrderLine> PurchaseOrderLines { get; set; }
    public DbSet<GoodsReceipt> GoodsReceipts { get; set; }
    public DbSet<GoodsReceiptLine> GoodsReceiptLines { get; set; }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        StampAssetUpdates();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        StampAssetUpdates();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    // Mobile clients sync assets by UpdatedAt, so every change must move it (status and location change in movement flows too).
    private void StampAssetUpdates()
    {
        var now = DateTime.Now;
        foreach (var entry in ChangeTracker.Entries<Asset>().Where(e => e.State is EntityState.Added or EntityState.Modified))
            entry.Entity.UpdatedAt = now;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<IdempotencyRecord>().HasKey(r => new { r.Key, r.Actor });

        modelBuilder.Entity<MaintenanceSchedule>().HasOne(s => s.Asset).WithMany().HasForeignKey(s => s.AssetId);
        modelBuilder.Entity<MaintenanceRecord>().HasOne(r => r.Asset).WithMany().HasForeignKey(r => r.AssetId);
        modelBuilder.Entity<MaintenanceRecord>().Property(r => r.Cost).HasPrecision(18, 2);

        modelBuilder.Entity<Asset>()
            .Property(a => a.PurchaseCost).HasPrecision(18, 2);

        modelBuilder.Entity<Asset>()
            .Property(a => a.SalvagePercent).HasPrecision(5, 2);

        modelBuilder.Entity<DepreciationProfile>()
            .Property(p => p.SalvagePercent).HasPrecision(5, 2);

        modelBuilder.Entity<PurchaseOrderLine>()
            .Property(l => l.UnitCost).HasPrecision(18, 2);

        modelBuilder.Entity<DisposalRecord>()
            .Property(a => a.BookValue).HasPrecision(18, 2);

        modelBuilder.Entity<DisposalRecord>()
            .Property(a => a.DisposalValue).HasPrecision(18, 2);

        modelBuilder.Entity<RepairRecord>()
            .Property(a => a.RepairCost).HasPrecision(18, 2);


        modelBuilder.Entity<FileStorage>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FileName).IsRequired().HasMaxLength(255);
            entity.Property(e => e.FileType).IsRequired().HasMaxLength(100);
            entity.Property(e => e.FileData).HasColumnType("BLOB");
            entity.Property(e => e.UploadDate).HasDefaultValueSql("SYSTIMESTAMP");
        });

        modelBuilder.Entity<Asset>()
            .HasOne(a => a.File)
            .WithOne(f => f.Asset)
            .HasForeignKey<Asset>(a => a.AssetImageId)
            .HasConstraintName("FK_Asset_FileStorage");

        // relationship one-to-one 
        modelBuilder.Entity<AssetMovement>()
            .HasOne(a => a.Asset)
            .WithOne(f => f.AssetMovement)
            .HasForeignKey<AssetMovement>(a => a.AssetId)
            .HasConstraintName("FK_AssetMovement_Asset");

        modelBuilder.Entity<RepairRecord>()
            .HasOne(a => a.Asset)
            .WithOne(f => f.RepairRecord)
            .HasForeignKey<RepairRecord>(a => a.AssetId)
            .HasConstraintName("FK_RepairRecord_Asset");

        modelBuilder.Entity<DisposalRecord>()
            .HasOne(a => a.Asset)
            .WithOne(f => f.DisposalRecord)
            .HasForeignKey<DisposalRecord>(a => a.AssetId)
            .HasConstraintName("FK_DisposalRecord_Asset");
        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.HasKey(e => new { e.UserId, e.RoleId });

            entity.HasOne(e => e.User)
                .WithMany(u => u.UserRoles)
                .HasForeignKey(e => e.UserId);

            entity.HasOne(e => e.Role)
                .WithMany(r => r.UserRoles)
                .HasForeignKey(e => e.RoleId);
        });
        modelBuilder.Entity<ProxyDelegation>(entity =>
        {
            entity.HasKey(e => e.Id);
        });
        modelBuilder.Entity<StaffRole>(entity =>
        {
            entity.HasKey(e => e.Id);
        });
        modelBuilder.Entity<EmpCategoryRole>(entity =>
        {
            entity.HasKey(e => e.Id);
        });
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("ID");
        });
        modelBuilder.ApplyConfiguration(new RoleSeeder());
        modelBuilder.ApplyConfiguration(new UserSeeder());
        //modelBuilder.ApplyConfiguration(new UserRoleSeeder());

        // BaseEntity is intentionally not mapped as its own entity/table - each derived
        // type (Setting, SettingType, Supplier) owns a single flat table with the base
        // columns baked in. Explicitly configuring BaseEntity here would make EF Core
        // switch to Table-Per-Type inheritance and expect a non-existent "BaseEntity" table.
        modelBuilder.Ignore<BaseEntity>();

        modelBuilder.Entity<Setting>()
            .Property(x => x.Status)
            .HasConversion<string>();

        modelBuilder.Entity<SettingType>()
            .Property(x => x.Status)
            .HasConversion<string>();

        modelBuilder.Entity<Supplier>()
            .Property(x => x.Status)
            .HasConversion<string>();

        OnModelCreatingPartial(modelBuilder);
    }
    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}