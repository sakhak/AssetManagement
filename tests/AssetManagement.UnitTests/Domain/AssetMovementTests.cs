using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Entities;
using AssetManagement.UnitTests.Support;

namespace AssetManagement.UnitTests.Domain;

public class AssetMovementTests
{
    private static AssetMovement NewMovement(string type, string status = MovementStatus.Pending) => new()
    {
        MovementType = type,
        Status = status,
        SourceLocation = "HO",
        DestinationLocation = "Branch A",
        CurrentCustodian = "Alice",
        Asset = TestDb.NewAsset()
    };

    [Theory]
    [InlineData(MovementStatus.Pending, true)]
    [InlineData(MovementStatus.PendingApproval, true)]
    [InlineData(MovementStatus.Dispatched, false)]
    [InlineData(ApprovalStatus.PendingApproval, true)]
    [InlineData(ApprovalStatus.Approved, true)]
    [InlineData(ApprovalStatus.Rejected, false)]
    public void CanBeDispatched_OnlyForPendingStatuses(string status, bool expected) =>
        NewMovement(MovementType.Transfer, status).CanBeDispatched.Should().Be(expected);

    [Fact]
    public void AwaitingApproval_WhenRequiredAndNotApproved()
    {
        var movement = NewMovement(MovementType.Disposal);
        movement.ApprovalRequired = true;

        movement.AwaitingApproval.Should().BeTrue();

        movement.ApprovalDate = DateTime.Now;
        movement.AwaitingApproval.Should().BeFalse();
    }

    [Fact]
    public void SendToApprove_SetsAuthorizerAndStatus()
    {
        var movement = NewMovement(MovementType.Disposal);

        movement.SendToApprove("A");

        movement.Authorizer.Should().Be("A");
        movement.Status.Should().Be(ApprovalStatus.PendingApproval);
        movement.CanBeDispatched.Should().BeTrue();
        movement.SendApproveDate.Should().NotBeNull();
    }

    [Fact]
    public void Dispatch_MarksAssetInTransit_AndAppendsComments()
    {
        var movement = NewMovement(MovementType.Transfer);
        movement.Comments = "first";

        movement.Dispatch("second");

        movement.Status.Should().Be(MovementStatus.Dispatched);
        movement.DispatchDate.Should().NotBeNull();
        movement.Comments.Should().Be("first" + Environment.NewLine + "second");
        movement.Asset!.Status.Should().Be(AssetStatus.InTransit);
    }

    [Fact]
    public void Accept_Transfer_MovesAssetToDestination_AndSetsNewCustodian()
    {
        var movement = NewMovement(MovementType.Transfer, MovementStatus.Dispatched);

        movement.Accept("Bob", null);

        movement.Status.Should().Be(MovementStatus.Accepted);
        movement.NewCustodian.Should().Be("Bob");
        movement.Asset!.Status.Should().Be(AssetStatus.InUse);
        movement.Asset.Location.Should().Be("Branch A");
    }

    [Theory]
    [InlineData(MovementType.Repair, AssetStatus.Maintenance)]
    [InlineData(MovementType.Disposal, AssetStatus.PendingDisposal)]
    public void Accept_NonTransfer_SetsAssetStatus_WithoutChangingCustodian(string type, string expected)
    {
        var movement = NewMovement(type, MovementStatus.Dispatched);

        movement.Accept("Bob", "ok");

        movement.NewCustodian.Should().BeNull();
        movement.Asset!.Status.Should().Be(expected);
        movement.Asset.Location.Should().Be("Head Office");
    }

    [Fact]
    public void ApplyDisposalDecision_CopiesApprovalData()
    {
        var movement = NewMovement(MovementType.Disposal);
        var disposal = new DisposalRecord { Status = ApprovalStatus.Approved, ApprovalDate = DateTime.Now, ApprovedBy = "boss" };

        movement.ApplyDisposalDecision(disposal, "fine");

        movement.Status.Should().Be(ApprovalStatus.Approved);
        movement.ApprovedBy.Should().Be("boss");
        movement.ApprovalReason.Should().Be("fine");
        movement.ApprovalDate.Should().Be(disposal.ApprovalDate);
    }
}
