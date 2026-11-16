using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Persistence.Repositories;

internal sealed class RepairRecordRepository(AppDbContext db) : IRepairRecordRepository
{
    public Task<RepairRecord?> FindAsync(int id, CancellationToken ct) =>
        db.RepairRecords.FirstOrDefaultAsync(m => m.Id == id, ct);

    public Task<RepairRecord?> GetByIdAndAssetAsync(int id, int assetId, CancellationToken ct) =>
        db.RepairRecords.FirstOrDefaultAsync(m => m.Id == id && m.AssetId == assetId, ct);

    public Task<RepairRecord?> GetByMovementAndAssetAsync(int movementId, int assetId, CancellationToken ct) =>
        db.RepairRecords.Where(x => x.AssetMovementId == movementId && x.AssetId == assetId).FirstOrDefaultAsync(ct);

    public Task<RepairRecord?> GetByMovementAsync(int movementId, CancellationToken ct) =>
        db.RepairRecords.FirstOrDefaultAsync(r => r.AssetMovementId == movementId, ct);

    public Task<RepairRecord?> GetFirstByAssetAsync(int assetId, CancellationToken ct) =>
        db.RepairRecords.FirstOrDefaultAsync(a => a.AssetId == assetId, ct);

    public void Add(RepairRecord record) => db.RepairRecords.Add(record);
}
