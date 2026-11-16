using AssetManagement.Domain.Constants;

namespace AssetManagement.Domain.Rules;

public static class MaintenanceRules
{
    /// <summary>The next service is one interval after the work was actually done, whether it was late or early.</summary>
    public static DateTime NextDue(DateTime performedDate, int intervalMonths) =>
        performedDate.Date.AddMonths(Math.Max(intervalMonths, 1));

    public static string DueState(DateTime nextDueDate, DateTime today, int leadDays)
    {
        var due = nextDueDate.Date;
        if (due < today.Date) return MaintenanceDueState.Overdue;
        return due <= today.Date.AddDays(Math.Max(leadDays, 0)) ? MaintenanceDueState.DueSoon : MaintenanceDueState.Upcoming;
    }

    /// <summary>Negative when overdue.</summary>
    public static int DaysUntilDue(DateTime nextDueDate, DateTime today) => (int)(nextDueDate.Date - today.Date).TotalDays;

    /// <summary>Work cannot be dated in the future (one day of slack for time zones) or before the asset existed.</summary>
    public static string? ValidatePerformedDate(DateTime performedDate, DateTime today, DateTime assetPurchaseDate)
    {
        if (performedDate.Date > today.Date.AddDays(1)) return "The work date cannot be in the future.";
        if (performedDate.Date < assetPurchaseDate.Date) return "The work date cannot be before the asset purchase date.";
        return null;
    }

    public static bool CanTakeOutOfService(string assetStatus) =>
        assetStatus is AssetStatus.InUse or AssetStatus.Available;
}
