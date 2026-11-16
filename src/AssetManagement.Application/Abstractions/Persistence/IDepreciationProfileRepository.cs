using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Abstractions.Persistence;

public interface IDepreciationProfileRepository
{
    Task<List<DepreciationProfile>> GetAllAsync(bool activeOnly, CancellationToken ct);
    Task<DepreciationProfile?> FindAsync(int id, CancellationToken ct);
    Task<bool> CodeExistsAsync(string code, CancellationToken ct);
    void Add(DepreciationProfile profile);
}
