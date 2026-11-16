using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Persistence.Repositories;

internal sealed class SettingRepository(AppDbContext db) : ISettingRepository
{
    public Task<List<Setting>> GetActiveByTypeCodeAsync(string typeCode, CancellationToken ct) =>
        db.Setting
            .Where(s => s.SettingType.Code == typeCode && s.Status == BaseStatus.Active)
            .OrderBy(s => s.NameEn)
            .ToListAsync(ct);
}
