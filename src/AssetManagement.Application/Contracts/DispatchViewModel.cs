using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Contracts;

public class DispatchViewModel
{
    public AssetMovement Movement { get; set; } = null!;
    public string QrCodeBase64 { get; set; } = string.Empty;
}
