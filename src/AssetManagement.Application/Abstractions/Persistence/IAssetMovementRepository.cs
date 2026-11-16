using AssetManagement.Application.Contracts;
using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Abstractions.Persistence;

public sealed record MovementCount(string? Type, string? Status, int Count);

public interface IAssetMovementRepository
{
    Task<(List<AssetMovement> Items, int Total)> GetPagedAsync(string? searchBy, string? search, int pageNumber, int pageSize, CancellationToken ct);
    Task<MovementTypeCountsViewModel> CountByTypeAsync(string? searchBy, string? search, CancellationToken ct);
    Task<AssetMovement?> FindAsync(int id, CancellationToken ct);
    Task<AssetMovement?> GetWithAssetAsync(int id, CancellationToken ct);
    Task<List<AssetMovement>> GetPendingForAssetAsync(int assetId, CancellationToken ct);
    Task<AssetMovement?> GetDispatchedByTrackingCodeAsync(string trackingCode, CancellationToken ct);
    Task<List<MovementCount>> GetTypeStatusCountsAsync(CancellationToken ct);
    Task<List<AssetMovement>> GetRecentAsync(int take, CancellationToken ct);
    Task<List<AssetMovement>> GetForReportAsync(DateTime? from, DateTime? to, string? type, string? status, CancellationToken ct);
    void Add(AssetMovement movement);
}
