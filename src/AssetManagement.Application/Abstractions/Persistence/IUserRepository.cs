using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Abstractions.Persistence;

public interface IUserRepository
{
    Task<User?> GetByMailAsync(string mail, bool asNoTracking, CancellationToken ct);
    Task<User?> GetByStaffIdAsync(string staffId, CancellationToken ct);
    Task<User?> FindAsync(int id, CancellationToken ct);
    Task<List<User>> GetAllAsync(bool asNoTracking, CancellationToken ct);
    Task<List<User>> GetWithNonAdminRolesAsync(CancellationToken ct);
    void Add(User user);
    void Update(User user);
}
