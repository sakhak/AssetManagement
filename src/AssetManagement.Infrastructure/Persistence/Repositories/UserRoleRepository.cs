using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Persistence.Repositories;

internal sealed class UserRoleRepository(AppDbContext db) : IUserRoleRepository
{
    public Task<UserRole?> GetFirstByUserAsync(int userId, CancellationToken ct) =>
        db.UserRoles.FirstOrDefaultAsync(ur => ur.UserId == userId, ct);

    public Task<List<UserRole>> GetAllAsync(CancellationToken ct) => db.UserRoles.AsNoTracking().ToListAsync(ct);

    public Task<List<UserRole>> GetNonAdminAsync(CancellationToken ct) =>
        db.UserRoles.AsNoTracking().Where(x => x.Role != null && x.Role.Name != RoleNames.Admin).ToListAsync(ct);

    public void Add(UserRole userRole) => db.UserRoles.Add(userRole);

    public void Remove(UserRole userRole) => db.UserRoles.Remove(userRole);

    public void RemoveRange(IEnumerable<UserRole> userRoles) => db.UserRoles.RemoveRange(userRoles);
}
