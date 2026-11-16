using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Rules;

namespace AssetManagement.UnitTests.Domain;

public class MovementRulesTests
{
    [Theory]
    [InlineData(AssetStatus.InUse, true, true, true)]
    [InlineData(AssetStatus.Available, true, true, true)]
    [InlineData(AssetStatus.Disposed, false, false, false)]
    [InlineData(AssetStatus.UnderRepair, false, true, true)]
    [InlineData(AssetStatus.Lost, false, false, true)]
    [InlineData(AssetStatus.Maintenance, true, false, true)]
    [InlineData(AssetStatus.Retired, true, true, false)]
    [InlineData("Something else", true, true, true)]
    [InlineData(null, true, true, true)]
    public void ResolveAllowedMovementTypes_MatchesStatus(string? status, bool transfer, bool repair, bool disposal)
    {
        var result = MovementRules.ResolveAllowedMovementTypes(status);

        result.Transter.Should().Be(transfer);
        result.Repair.Should().Be(repair);
        result.Deposal.Should().Be(disposal);
    }

    [Theory]
    [InlineData(MovementType.Transfer, MovementStatus.Dispatched, AssetStatus.InTransit)]
    [InlineData(MovementType.Transfer, MovementStatus.Accepted, AssetStatus.InUse)]
    [InlineData(MovementType.Repair, MovementStatus.Accepted, AssetStatus.Maintenance)]
    [InlineData(MovementType.Disposal, MovementStatus.Accepted, AssetStatus.PendingDisposal)]
    [InlineData(MovementType.Transfer, MovementStatus.Pending, AssetStatus.Available)]
    public void AssetStatusFor_MapsMovementState(string type, string movementStatus, string expected) =>
        MovementRules.AssetStatusFor(type, movementStatus).Should().Be(expected);
}
