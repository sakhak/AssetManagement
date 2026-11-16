using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Persistence.Repositories;

internal sealed class StaffRoleRepository(AppDbContext db) : IStaffRoleRepository
{
    public Task<List<StaffRole>> GetActiveAsync(CancellationToken ct) =>
        db.StaffRoles.Where(x => x.Status == StatusCode.Active).ToListAsync(ct);

    public Task<StaffRole?> FindAsync(int id, CancellationToken ct) =>
        db.StaffRoles.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<string?> GetRoleNameByPositionAsync(string? position, CancellationToken ct) =>
        db.StaffRoles.Where(x => x.StaffPosition == position).Select(x => x.RoleName).FirstOrDefaultAsync(ct);

    public async Task<int> GetMaxIdAsync(CancellationToken ct) => await db.StaffRoles.MaxAsync(r => (int?)r.Id, ct) ?? 0;

    public void Add(StaffRole staffRole) => db.StaffRoles.Add(staffRole);

    public void Update(StaffRole staffRole) => db.StaffRoles.Update(staffRole);
}
