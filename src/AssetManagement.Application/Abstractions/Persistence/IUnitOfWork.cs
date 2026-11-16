namespace AssetManagement.Application.Abstractions.Persistence;

public interface IUnitOfWork
{
    IAssetRepository Assets { get; }
    IAssetMovementRepository Movements { get; }
    IRepairRecordRepository RepairRecords { get; }
    IDisposalRecordRepository DisposalRecords { get; }
    IUserRepository Users { get; }
    IUserRoleRepository UserRoles { get; }
    IRoleRepository Roles { get; }
    IStaffRoleRepository StaffRoles { get; }
    IEmpCategoryRoleRepository CategoryRoles { get; }
    IProxyDelegationRepository ProxyDelegations { get; }
    ISettingRepository Settings { get; }
    ISearchRepository Searches { get; }
    IDepreciationProfileRepository DepreciationProfiles { get; }
    IPurchaseOrderRepository PurchaseOrders { get; }
    IGoodsReceiptRepository GoodsReceipts { get; }
    IAssetCategoryRepository AssetCategories { get; }
    IMaintenanceRepository Maintenance { get; }
    ISupplierRepository Suppliers { get; }
    ISystemLogRepository SystemLogs { get; }

    Task<int> SaveChangesAsync(CancellationToken ct = default);
    Task BeginTransactionAsync(CancellationToken ct = default);
    Task CommitTransactionAsync(CancellationToken ct = default);
    Task RollbackTransactionAsync(CancellationToken ct = default);
}
