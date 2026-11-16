using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Persistence.Repositories;

internal sealed class RoleRepository(AppDbContext db) : IRoleRepository
{
    public Task<List<Role>> GetAllOrderedAsync(CancellationToken ct) =>
        db.Roles.AsNoTracking().OrderBy(x => x.Id).ToListAsync(ct);

    public Task<List<Role>> GetAllAsync(CancellationToken ct) => db.Roles.AsNoTracking().ToListAsync(ct);

    public Task<List<Role>> GetNonAdminAsync(CancellationToken ct) =>
        db.Roles.AsNoTracking().Where(x => x.Name != RoleNames.Admin).ToListAsync(ct);

    public async Task<bool> ExistsByNameAsync(string name, CancellationToken ct) =>
        await db.Roles.AsNoTracking().CountAsync(x => x.Name == name, ct) > 0;

    public async Task<Role?> FindAsync(int id, CancellationToken ct) => await db.Roles.FindAsync([id], ct);

    public Task<Role?> GetByNameAsync(string name, CancellationToken ct) =>
        db.Roles.FirstOrDefaultAsync(r => r.Name == name, ct);

    public Task<int> GetIdByNameAsync(string name, CancellationToken ct) =>
        db.Roles.Where(r => r.Name == name).Select(r => r.Id).FirstOrDefaultAsync(ct);

    public async Task<int> GetMaxIdAsync(CancellationToken ct) => await db.Roles.MaxAsync(r => (int?)r.Id, ct) ?? 0;

    public void Add(Role role) => db.Roles.Add(role);

    public void RemoveRange(IEnumerable<Role> roles) => db.Roles.RemoveRange(roles);
}
