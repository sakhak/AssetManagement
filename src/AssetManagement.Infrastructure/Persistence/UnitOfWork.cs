using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore.Storage;

namespace AssetManagement.Infrastructure.Persistence;

public sealed class UnitOfWork(AppDbContext db) : IUnitOfWork, IDisposable
{
    private IDbContextTransaction? _transaction;
    private int _depth;

    public IAssetRepository Assets { get; } = new AssetRepository(db);
    public IAssetMovementRepository Movements { get; } = new AssetMovementRepository(db);
    public IRepairRecordRepository RepairRecords { get; } = new RepairRecordRepository(db);
    public IDisposalRecordRepository DisposalRecords { get; } = new DisposalRecordRepository(db);
    public IUserRepository Users { get; } = new UserRepository(db);
    public IUserRoleRepository UserRoles { get; } = new UserRoleRepository(db);
    public IRoleRepository Roles { get; } = new RoleRepository(db);
    public IStaffRoleRepository StaffRoles { get; } = new StaffRoleRepository(db);
    public IEmpCategoryRoleRepository CategoryRoles { get; } = new EmpCategoryRoleRepository(db);
    public IProxyDelegationRepository ProxyDelegations { get; } = new ProxyDelegationRepository(db);
    public ISettingRepository Settings { get; } = new SettingRepository(db);
    public ISearchRepository Searches { get; } = new SearchRepository(db);
    public IDepreciationProfileRepository DepreciationProfiles { get; } = new DepreciationProfileRepository(db);
    public IPurchaseOrderRepository PurchaseOrders { get; } = new PurchaseOrderRepository(db);
    public IGoodsReceiptRepository GoodsReceipts { get; } = new GoodsReceiptRepository(db);
    public IAssetCategoryRepository AssetCategories { get; } = new AssetCategoryRepository(db);
    public IMaintenanceRepository Maintenance { get; } = new MaintenanceRepository(db);
    public ISupplierRepository Suppliers { get; } = new SupplierRepository(db);
    public ISystemLogRepository SystemLogs { get; } = new SystemLogRepository(db);

    public Task<int> SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);

    public async Task BeginTransactionAsync(CancellationToken ct = default)
    {
        if (_depth++ == 0)
            _transaction = await db.Database.BeginTransactionAsync(ct);
    }

    public async Task CommitTransactionAsync(CancellationToken ct = default)
    {
        if (_depth == 0) return;
        if (--_depth > 0) return;

        await _transaction!.CommitAsync(ct);
        await DisposeTransactionAsync();
    }

    public async Task RollbackTransactionAsync(CancellationToken ct = default)
    {
        if (_transaction is null) return;

        _depth = 0;
        await _transaction.RollbackAsync(ct);
        await DisposeTransactionAsync();
        db.ChangeTracker.Clear();
    }

    private async Task DisposeTransactionAsync()
    {
        if (_transaction is not null) await _transaction.DisposeAsync();
        _transaction = null;
    }

    public void Dispose() => _transaction?.Dispose();
}
