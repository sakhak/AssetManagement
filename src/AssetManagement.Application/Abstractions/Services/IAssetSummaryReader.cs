using AssetManagement.Application.Contracts;

namespace AssetManagement.Application.Abstractions.Services;

public interface IAssetSummaryReader
{
    Task<TotalAssetsViewModel> GetAsync(CancellationToken ct);
}
