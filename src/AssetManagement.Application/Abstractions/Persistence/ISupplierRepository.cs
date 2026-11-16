using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Enums;

namespace AssetManagement.Application.Abstractions.Persistence;

public sealed record SupplierCounts(int Total, int Active, int Inactive);

public interface ISupplierRepository
{
    Task<(List<Supplier> Items, int Total)> GetPagedAsync(string? search, BaseStatus? status, int pageNumber, int pageSize, CancellationToken ct);
    Task<SupplierCounts> GetCountsAsync(CancellationToken ct);
    Task<List<Supplier>> GetActiveAsync(CancellationToken ct);
    Task<Supplier?> FindAsync(Guid id, CancellationToken ct);
    Task<bool> ExistsAsync(string fullName, string? phoneNumber, Guid? excludeId, CancellationToken ct);
    void Add(Supplier supplier);
}
