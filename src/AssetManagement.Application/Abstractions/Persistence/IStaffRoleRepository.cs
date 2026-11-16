using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Abstractions.Persistence;

public interface IStaffRoleRepository
{
    Task<List<StaffRole>> GetActiveAsync(CancellationToken ct);
    Task<StaffRole?> FindAsync(int id, CancellationToken ct);
    Task<string?> GetRoleNameByPositionAsync(string? position, CancellationToken ct);
    Task<int> GetMaxIdAsync(CancellationToken ct);
    void Add(StaffRole staffRole);
    void Update(StaffRole staffRole);
}
