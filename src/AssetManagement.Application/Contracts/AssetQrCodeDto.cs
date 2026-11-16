using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Contracts;

public class AssetQrCodeDto
{
    public Asset Asset { get; set; } = null!;
    public string QrCodeBase64 { get; set; } = string.Empty;
}
