using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Persistence.Repositories;

internal sealed class AssetRepository(AppDbContext db) : IAssetRepository
{
    public async Task<(List<Asset> Items, int Total)> GetPagedAsync(
        string? searchBy, string? search, int pageNumber, int pageSize, DateTime? updatedSince, CancellationToken ct)
    {
        // A sync request (updatedSince) also returns deleted assets, so a client cache can remove them.
        IQueryable<Asset> query = updatedSince is { } since
            ? db.Assets.Where(a => a.UpdatedAt > since)
            : db.Assets.Where(a => a.Deleted == 0);

        if (!string.IsNullOrEmpty(searchBy) && !string.IsNullOrEmpty(search))
        {
            var term = search.ToLower();
            query = searchBy switch
            {
                "AssetNumber" => query.Where(a => a.AssetNumber.ToLower().Contains(term)),
                "AssetName" => query.Where(a => a.AssetName.ToLower().Contains(term)),
                "Department" => query.Where(a => a.Department.ToLower().Contains(term)),
                "Status" => query.Where(a => a.Status.ToLower().Contains(term)),
                "Location" => query.Where(a => a.Location.ToLower().Contains(term)),
                "Category" => int.TryParse(search, out var categoryId)
                    ? query.Where(a => a.CategoryId == categoryId)
                    : query.Where(a => false),
                _ => query
            };
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(a => a.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public Task<Asset?> GetActiveByIdAsync(int id, CancellationToken ct) =>
        db.Assets.FirstOrDefaultAsync(a => a.Id == id && a.Deleted == 0, ct);

    public Task<Asset?> GetActiveBySlugAsync(
    string slug, CancellationToken ct) =>
    db.Assets
        .Include(a => a.File)
        .FirstOrDefaultAsync(
            a => a.Slug == slug && a.Deleted == 0, ct);

    public Task<Asset?> GetActiveByNumberAsync(string assetNumber, CancellationToken ct)
    {
        var normalized = assetNumber.Trim().ToLower();
        return db.Assets.FirstOrDefaultAsync(a => a.AssetNumber.ToLower() == normalized && a.Deleted == 0, ct);
    }

    public async Task<Asset?> FindAsync(int id, CancellationToken ct) => await db.Assets.FindAsync([id], ct);

    public async Task<bool> SlugExistsAsync(string slug, CancellationToken ct) =>
        await db.Assets.CountAsync(a => a.Slug == slug, ct) > 0;

    public Task<List<string>> GetExistingAssetNumbersAsync(IReadOnlyCollection<string> assetNumbers, CancellationToken ct) =>
        db.Assets.Where(a => assetNumbers.Contains(a.AssetNumber) && a.Deleted == 0)
            .Select(a => a.AssetNumber).ToListAsync(ct);

    public Task<List<Asset>> GetForDepreciationAsync(string? department, string? location, int? profileId, CancellationToken ct)
    {
        IQueryable<Asset> query = db.Assets.AsNoTracking().Where(a => a.Deleted == 0);

        if (!string.IsNullOrWhiteSpace(department)) query = query.Where(a => a.Department == department);
        if (!string.IsNullOrWhiteSpace(location)) query = query.Where(a => a.Location == location);
        if (profileId.HasValue) query = query.Where(a => a.DepreciationProfileId == profileId);

        return query.ToListAsync(ct);
    }

    public Task<List<Asset>> GetForRegisterAsync(
        string? department, string? location, string? status, DateTime? purchasedFrom, DateTime? purchasedTo, int? categoryId, CancellationToken ct)
    {
        IQueryable<Asset> query = db.Assets.AsNoTracking().Where(a => a.Deleted == 0);

        if (!string.IsNullOrWhiteSpace(department)) query = query.Where(a => a.Department == department);
        if (!string.IsNullOrWhiteSpace(location)) query = query.Where(a => a.Location == location);
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(a => a.Status == status);
        if (categoryId.HasValue) query = query.Where(a => a.CategoryId == categoryId);
        if (purchasedFrom is { } from) query = query.Where(a => a.PurchaseDate >= from);
        if (purchasedTo is { } to) query = query.Where(a => a.PurchaseDate < to.Date.AddDays(1));

        return query.OrderBy(a => a.AssetNumber).ToListAsync(ct);
    }

    public void Add(Asset asset) => db.Assets.Add(asset);
}
