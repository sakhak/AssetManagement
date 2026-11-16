using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Abstractions.Persistence;

public interface IUserRoleRepository
{
    Task<UserRole?> GetFirstByUserAsync(int userId, CancellationToken ct);
    Task<List<UserRole>> GetAllAsync(CancellationToken ct);
    Task<List<UserRole>> GetNonAdminAsync(CancellationToken ct);
    void Add(UserRole userRole);
    void Remove(UserRole userRole);
    void RemoveRange(IEnumerable<UserRole> userRoles);
}
