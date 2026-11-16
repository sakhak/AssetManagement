using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Persistence.Repositories;

internal sealed class UserRepository(AppDbContext db) : IUserRepository
{
    public Task<User?> GetByMailAsync(string mail, bool asNoTracking, CancellationToken ct)
    {
        var query = asNoTracking ? db.Users.AsNoTracking() : db.Users;
        return query.FirstOrDefaultAsync(x => x.Mail == mail, ct);
    }

    public Task<User?> GetByStaffIdAsync(string staffId, CancellationToken ct) =>
        db.Users.FirstOrDefaultAsync(u => u.StaffId == staffId, ct);

    public async Task<User?> FindAsync(int id, CancellationToken ct) => await db.Users.FindAsync([id], ct);

    public Task<List<User>> GetAllAsync(bool asNoTracking, CancellationToken ct)
    {
        var query = asNoTracking ? db.Users.AsNoTracking() : db.Users;
        return query.ToListAsync(ct);
    }

    public Task<List<User>> GetWithNonAdminRolesAsync(CancellationToken ct) =>
        db.Users.AsNoTracking()
            .Where(x => x.UserRoles.Any(ur => ur.Role != null && ur.Role.Name != RoleNames.Admin))
            .ToListAsync(ct);

    public void Add(User user) => db.Users.Add(user);

    public void Update(User user) => db.Users.Update(user);
}
