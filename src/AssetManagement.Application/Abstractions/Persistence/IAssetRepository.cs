using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Abstractions.Persistence;

public interface IAssetRepository
{
    Task<(List<Asset> Items, int Total)> GetPagedAsync(string? searchBy, string? search, int pageNumber, int pageSize, DateTime? updatedSince, CancellationToken ct);
    Task<Asset?> GetActiveByIdAsync(int id, CancellationToken ct);
    Task<Asset?> GetActiveBySlugAsync(string slug, CancellationToken ct);
    Task<Asset?> GetActiveByNumberAsync(string assetNumber, CancellationToken ct);
    Task<Asset?> FindAsync(int id, CancellationToken ct);
    Task<bool> SlugExistsAsync(string slug, CancellationToken ct);
    Task<List<string>> GetExistingAssetNumbersAsync(IReadOnlyCollection<string> assetNumbers, CancellationToken ct);
    Task<List<Asset>> GetForDepreciationAsync(string? department, string? location, int? profileId, CancellationToken ct);
    Task<List<Asset>> GetForRegisterAsync(string? department, string? location, string? status, DateTime? purchasedFrom, DateTime? purchasedTo, int? categoryId, CancellationToken ct);
    void Add(Asset asset);
}
