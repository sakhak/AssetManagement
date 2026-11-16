using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Abstractions.Persistence;

public interface IAssetCategoryRepository
{
    Task<(List<AssetCategory> Items, int Total)> GetPagedAsync(string? search, string? status, int pageNumber, int pageSize, CancellationToken ct);
    Task<List<AssetCategory>> GetAllAsync(bool activeOnly, DateTime? updatedSince, CancellationToken ct);
    Task<AssetCategory?> FindAsync(int id, CancellationToken ct);
    Task<AssetCategory?> FindByCodeAsync(string code, CancellationToken ct);
    Task<bool> CodeExistsAsync(string code, CancellationToken ct);
    Task<Dictionary<int, int>> GetAssetCountsAsync(CancellationToken ct);
    void Add(AssetCategory category);
}
