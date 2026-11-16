using AssetManagement.Application.Contracts;
using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Abstractions.Persistence;

public interface IDisposalRecordRepository
{
    Task<(List<DisposalRecord> Items, int Total)> GetPagedAsync(string? searchBy, string? search, int pageNumber, int pageSize, CancellationToken ct);
    Task<DisposalTypeCountsViewModel> CountsAsync(string? searchBy, string? search, CancellationToken ct);
    Task<DisposalRecord?> FindAsync(int id, CancellationToken ct);
    Task<DisposalRecord?> GetSingleByMovementAndAssetAsync(int movementId, int assetId, CancellationToken ct);
    Task<DisposalRecord?> GetByMovementAsync(int movementId, CancellationToken ct);
    Task<DisposalRecord?> GetFirstByAssetAsync(int assetId, CancellationToken ct);
    Task<List<DisposalRecord>> GetForReportAsync(DateTime? from, DateTime? to, string? status, CancellationToken ct);
    void Add(DisposalRecord record);
}
