using AssetManagement.Application.Abstractions.Models;

namespace AssetManagement.Application.Abstractions.Persistence;

public interface IProxyDelegationRepository
{
    Task<ProxyDelegationInfo?> GetActiveAsync(string? staffId, DateTime today, CancellationToken ct);
}
