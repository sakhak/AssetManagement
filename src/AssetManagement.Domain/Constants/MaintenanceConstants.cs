namespace AssetManagement.Domain.Constants;

public static class MaintenanceType
{
    public const string Preventive = "Preventive";
    public const string Corrective = "Corrective";

    public static readonly string[] All = [Preventive, Corrective];
}

public static class MaintenanceStatus
{
    public const string Planned = "Planned";
    public const string InProgress = "InProgress";
    public const string Done = "Done";
    public const string Cancelled = "Cancelled";

    public static readonly string[] All = [Planned, InProgress, Done, Cancelled];
}

public static class MaintenanceDueState
{
    public const string Overdue = "Overdue";
    public const string DueSoon = "DueSoon";
    public const string Upcoming = "Upcoming";
}
