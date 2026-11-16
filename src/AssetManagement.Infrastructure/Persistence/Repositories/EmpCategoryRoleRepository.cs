using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Persistence.Repositories;

internal sealed class EmpCategoryRoleRepository(AppDbContext db) : IEmpCategoryRoleRepository
{
    public Task<List<EmpCategoryRole>> GetActiveAsync(CancellationToken ct) =>
        db.EmpCategoryRoles.AsNoTracking().Where(x => x.Status == StatusCode.Active).ToListAsync(ct);

    public Task<EmpCategoryRole?> FindAsync(int id, CancellationToken ct) =>
        db.EmpCategoryRoles.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<string?> GetRoleNameByCategoryAsync(string? empCategory, CancellationToken ct) =>
        db.EmpCategoryRoles.Where(x => x.EmpCategory == empCategory).Select(x => x.RoleName).FirstOrDefaultAsync(ct);

    public async Task<int> GetMaxIdAsync(CancellationToken ct) =>
        await db.EmpCategoryRoles.MaxAsync(r => (int?)r.Id, ct) ?? 0;

    public void Add(EmpCategoryRole categoryRole) => db.EmpCategoryRoles.Add(categoryRole);

    public void Update(EmpCategoryRole categoryRole) => db.EmpCategoryRoles.Update(categoryRole);
}
