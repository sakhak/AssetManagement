using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Persistence.Repositories;

internal sealed class AssetCategoryRepository(AppDbContext db) : IAssetCategoryRepository
{
    public async Task<(List<AssetCategory> Items, int Total)> GetPagedAsync(
        string? search, string? status, int pageNumber, int pageSize, CancellationToken ct)
    {
        IQueryable<AssetCategory> query = db.AssetCategories.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(c => c.Status == status);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(c =>
                c.Code.ToLower().Contains(term) ||
                c.Name.ToLower().Contains(term) ||
                (c.Description != null && c.Description.ToLower().Contains(term)));
        }

        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(c => c.Name).Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return (items, total);
    }

    public Task<List<AssetCategory>> GetAllAsync(bool activeOnly, DateTime? updatedSince, CancellationToken ct)
    {
        IQueryable<AssetCategory> query = db.AssetCategories.AsNoTracking();

        if (activeOnly) query = query.Where(c => c.Status == StatusCode.Active);
        if (updatedSince is { } since) query = query.Where(c => (c.UpdatedAt ?? c.CreatedAt) > since);

        return query.OrderBy(c => c.Name).ToListAsync(ct);
    }

    public async Task<AssetCategory?> FindAsync(int id, CancellationToken ct) => await db.AssetCategories.FindAsync([id], ct);

    public Task<AssetCategory?> FindByCodeAsync(string code, CancellationToken ct)
    {
        var normalized = code.Trim().ToUpper();
        return db.AssetCategories.FirstOrDefaultAsync(c => c.Code == normalized, ct);
    }

    public async Task<bool> CodeExistsAsync(string code, CancellationToken ct)
    {
        var normalized = code.Trim().ToUpper();
        return await db.AssetCategories.CountAsync(c => c.Code == normalized, ct) > 0;
    }

    public async Task<Dictionary<int, int>> GetAssetCountsAsync(CancellationToken ct)
    {
        var rows = await db.Assets
            .Where(a => a.Deleted == 0 && a.CategoryId != null)
            .GroupBy(a => a.CategoryId!.Value)
            .Select(g => new { CategoryId = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        return rows.ToDictionary(r => r.CategoryId, r => r.Count);
    }

    public void Add(AssetCategory category) => db.AssetCategories.Add(category);
}
