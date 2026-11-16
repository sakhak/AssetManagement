using AssetManagement.Domain.Constants;

namespace AssetManagement.Domain.Rules;

public static class MovementRules
{
    public static PermOfMovement ResolveAllowedMovementTypes(string? assetStatus) => assetStatus switch
    {
        AssetStatus.InUse or AssetStatus.Available => new() { Transter = true, Repair = true, Deposal = true },
        AssetStatus.Disposed => new() { Transter = false, Repair = false, Deposal = false },
        AssetStatus.UnderRepair => new() { Transter = false, Repair = true, Deposal = true },
        AssetStatus.Lost => new() { Transter = false, Repair = false, Deposal = true },
        AssetStatus.Maintenance => new() { Transter = true, Repair = false, Deposal = true },
        AssetStatus.Retired => new() { Transter = true, Repair = true, Deposal = false },
        _ => new() { Transter = true, Repair = true, Deposal = true }
    };

    public static string AssetStatusFor(string? movementType, string movementStatus) => movementStatus switch
    {
        MovementStatus.Dispatched => AssetStatus.InTransit,
        MovementStatus.Accepted => movementType switch
        {
            MovementType.Transfer => AssetStatus.InUse,
            MovementType.Repair => AssetStatus.Maintenance,
            MovementType.Disposal => AssetStatus.PendingDisposal,
            _ => AssetStatus.InUse
        },
        _ => AssetStatus.Available
    };
}
