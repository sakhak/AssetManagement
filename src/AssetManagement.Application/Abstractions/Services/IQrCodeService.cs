using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Abstractions.Services;

public interface IQrCodeService
{
    string GenerateAssetQrCodeBase64(Asset asset);
    string GenerateTrackingQrCodeBase64(AssetMovement movement);
}
