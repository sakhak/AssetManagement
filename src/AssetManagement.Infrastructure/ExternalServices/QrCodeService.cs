using AssetManagement.Application.Abstractions.Services;
using AssetManagement.Domain.Entities;
using QRCoder;

namespace AssetManagement.Infrastructure.ExternalServices;

public sealed class QrCodeService : IQrCodeService
{
    public string GenerateAssetQrCodeBase64(Asset asset)
    {
        var content = $"Asset Number: {asset.AssetNumber}\n" +
                      $"Asset Name: {asset.AssetName}\n" +
                      $"Department: {asset.Department}\n" +
                      $"Description: {asset.Description}";

        var data = new QRCodeGenerator().CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
        return Convert.ToBase64String(new PngByteQRCode(data).GetGraphic(20));
    }

    public string GenerateTrackingQrCodeBase64(AssetMovement movement)
    {
        var content = $"TRACK:{movement.TrackingCode}\n" +
                      $"Asset: {movement.Asset!.AssetName}\n" +
                      $"Type: {movement.MovementType}\n" +
                      $"From: {movement.SourceLocation}\n" +
                      $"To: {movement.DestinationLocation}";

        var data = new QRCodeGenerator().CreateQrCode(content, QRCodeGenerator.ECCLevel.Q, true);
        return Convert.ToBase64String(new PngByteQRCode(data).GetGraphic(8));
    }
}
