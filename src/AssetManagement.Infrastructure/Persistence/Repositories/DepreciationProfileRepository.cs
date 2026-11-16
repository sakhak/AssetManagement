using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Persistence.Repositories;

internal sealed class DepreciationProfileRepository(AppDbContext db) : IDepreciationProfileRepository
{
    public Task<List<DepreciationProfile>> GetAllAsync(bool activeOnly, CancellationToken ct)
    {
        IQueryable<DepreciationProfile> query = db.DepreciationProfiles;
        if (activeOnly) query = query.Where(p => p.Status == StatusCode.Active);
        return query.OrderBy(p => p.Code).ToListAsync(ct);
    }

    public async Task<DepreciationProfile?> FindAsync(int id, CancellationToken ct) =>
        await db.DepreciationProfiles.FindAsync([id], ct);

    public async Task<bool> CodeExistsAsync(string code, CancellationToken ct) =>
        await db.DepreciationProfiles.CountAsync(p => p.Code == code, ct) > 0;

    public void Add(DepreciationProfile profile) => db.DepreciationProfiles.Add(profile);
}
