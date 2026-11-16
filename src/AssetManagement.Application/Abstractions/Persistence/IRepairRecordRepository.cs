using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Abstractions.Persistence;

public interface IRepairRecordRepository
{
    Task<RepairRecord?> FindAsync(int id, CancellationToken ct);
    Task<RepairRecord?> GetByIdAndAssetAsync(int id, int assetId, CancellationToken ct);
    Task<RepairRecord?> GetByMovementAndAssetAsync(int movementId, int assetId, CancellationToken ct);
    Task<RepairRecord?> GetByMovementAsync(int movementId, CancellationToken ct);
    Task<RepairRecord?> GetFirstByAssetAsync(int assetId, CancellationToken ct);
    void Add(RepairRecord record);
}
