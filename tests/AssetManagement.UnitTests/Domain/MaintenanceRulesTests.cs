using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Rules;

namespace AssetManagement.UnitTests.Domain;

public class MaintenanceRulesTests
{
    private static readonly DateTime Today = new(2026, 10, 7);

    [Theory]
    [InlineData("2026-10-07", 12, "2027-10-07")]
    [InlineData("2026-01-31", 1, "2026-02-28")]
    [InlineData("2026-10-07", 3, "2027-01-07")]
    [InlineData("2026-10-07", 0, "2026-11-07")]
    public void NextDue_IsOneIntervalAfterTheWork(string performed, int months, string expected) =>
        MaintenanceRules.NextDue(DateTime.Parse(performed), months).Should().Be(DateTime.Parse(expected));

    [Theory]
    [InlineData("2026-10-06", 14, MaintenanceDueState.Overdue)]
    [InlineData("2026-10-07", 14, MaintenanceDueState.DueSoon)]
    [InlineData("2026-10-21", 14, MaintenanceDueState.DueSoon)]
    [InlineData("2026-10-22", 14, MaintenanceDueState.Upcoming)]
    [InlineData("2026-10-08", 0, MaintenanceDueState.Upcoming)]
    [InlineData("2026-10-07", 0, MaintenanceDueState.DueSoon)]
    public void DueState_UsesTheLeadWindow(string due, int lead, string expected) =>
        MaintenanceRules.DueState(DateTime.Parse(due), Today, lead).Should().Be(expected);

    [Theory]
    [InlineData("2026-10-10", 3)]
    [InlineData("2026-10-07", 0)]
    [InlineData("2026-10-01", -6)]
    public void DaysUntilDue_IsNegativeWhenOverdue(string due, int expected) =>
        MaintenanceRules.DaysUntilDue(DateTime.Parse(due), Today).Should().Be(expected);

    [Fact]
    public void PerformedDate_CannotBeFutureOrBeforePurchase()
    {
        var purchased = new DateTime(2025, 1, 1);

        MaintenanceRules.ValidatePerformedDate(Today, Today, purchased).Should().BeNull();
        MaintenanceRules.ValidatePerformedDate(Today.AddDays(1), Today, purchased).Should().BeNull("one day of time-zone slack");
        MaintenanceRules.ValidatePerformedDate(Today.AddDays(2), Today, purchased).Should().Contain("future");
        MaintenanceRules.ValidatePerformedDate(new DateTime(2024, 12, 31), Today, purchased).Should().Contain("before");
    }

    [Theory]
    [InlineData(AssetStatus.InUse, true)]
    [InlineData(AssetStatus.Available, true)]
    [InlineData(AssetStatus.InTransit, false)]
    [InlineData(AssetStatus.Disposed, false)]
    [InlineData(AssetStatus.Maintenance, false)]
    public void OnlyAssetsInUseOrAvailableCanBeTakenOutOfService(string status, bool expected) =>
        MaintenanceRules.CanTakeOutOfService(status).Should().Be(expected);
}
