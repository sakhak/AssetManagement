using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Abstractions.Persistence;

public interface ISettingRepository
{
    Task<List<Setting>> GetActiveByTypeCodeAsync(string typeCode, CancellationToken ct);
}
