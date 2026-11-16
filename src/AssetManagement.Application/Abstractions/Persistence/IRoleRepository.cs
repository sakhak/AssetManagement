using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Abstractions.Persistence;

public interface IRoleRepository
{
    Task<List<Role>> GetAllOrderedAsync(CancellationToken ct);
    Task<List<Role>> GetAllAsync(CancellationToken ct);
    Task<List<Role>> GetNonAdminAsync(CancellationToken ct);
    Task<bool> ExistsByNameAsync(string name, CancellationToken ct);
    Task<Role?> FindAsync(int id, CancellationToken ct);
    Task<Role?> GetByNameAsync(string name, CancellationToken ct);
    Task<int> GetIdByNameAsync(string name, CancellationToken ct);
    Task<int> GetMaxIdAsync(CancellationToken ct);
    void Add(Role role);
    void RemoveRange(IEnumerable<Role> roles);
}
