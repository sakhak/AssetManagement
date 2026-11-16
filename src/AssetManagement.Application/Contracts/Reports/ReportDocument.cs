namespace AssetManagement.Application.Contracts.Reports;

public enum ReportColumnKind
{
    Text,
    Integer,
    Money,
    Percent,
    Date
}

public sealed record ReportColumn(string Header, ReportColumnKind Kind = ReportColumnKind.Text);

public sealed class ReportTable
{
    public string Name { get; set; } = string.Empty;
    public List<ReportColumn> Columns { get; set; } = [];
    public List<object?[]> Rows { get; set; } = [];
    public List<object?[]> TotalRows { get; set; } = [];
}

public sealed class ReportDocument
{
    public string Key { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; } = DateTime.Now;
    public string GeneratedBy { get; set; } = string.Empty;
    public List<KeyValuePair<string, string>> Parameters { get; set; } = [];
    public List<ReportTable> Tables { get; set; } = [];
}

public sealed record ReportFilter(
    DateTime? From = null,
    DateTime? To = null,
    DateTime? AsOf = null,
    string? Department = null,
    string? Location = null,
    string? Status = null,
    string? Type = null,
    int? ProfileId = null,
    int? CategoryId = null);

[Flags]
public enum ReportFilterFields
{
    None = 0,
    DateRange = 1,
    AsOf = 2,
    Department = 4,
    Location = 8,
    Status = 16,
    Type = 32,
    Profile = 64,
    Category = 128
}

public sealed record ReportDefinition(
    string Key,
    string Title,
    string Description,
    string Permission,
    ReportFilterFields Filters,
    string DateRangeLabel = "Date range");

public static class ReportCatalog
{
    public const string AssetRegister = "asset-register";
    public const string Depreciation = "depreciation";
    public const string Movements = "movements";
    public const string Disposals = "disposals";
    public const string MaintenanceHistory = "maintenance-history";
    public const string MaintenanceUpcoming = "maintenance-upcoming";

    public const string ViewPermission = "REPORT_VIEW";
    public const string DepreciationPermission = "REPORT_DEPRECIATION";

    public static IReadOnlyList<ReportDefinition> All { get; } =
    [
        new(AssetRegister, "Asset Register",
            "Every asset with its location, status, cost, accumulated depreciation and book value.",
            ViewPermission, ReportFilterFields.Department | ReportFilterFields.Location | ReportFilterFields.Status | ReportFilterFields.Category | ReportFilterFields.DateRange | ReportFilterFields.AsOf,
            "Purchase date"),
        new(Depreciation, "Depreciation Report",
            "Totals per currency, a summary per department and profile, and the per-asset detail.",
            DepreciationPermission, ReportFilterFields.Department | ReportFilterFields.Location | ReportFilterFields.Profile | ReportFilterFields.AsOf),
        new(Movements, "Movement Log",
            "Transfers, repairs and disposals requested in the period, with custodians and approval trail.",
            ViewPermission, ReportFilterFields.DateRange | ReportFilterFields.Type | ReportFilterFields.Status, "Request date"),
        new(Disposals, "Disposal Report",
            "Disposals with book value at disposal, disposal value, buyer and approval.",
            ViewPermission, ReportFilterFields.DateRange | ReportFilterFields.Status, "Disposal / approval date"),
        new(MaintenanceHistory, "Maintenance History",
            "Preventive and corrective work with who did it, the vendor and the cost.",
            ViewPermission, ReportFilterFields.DateRange | ReportFilterFields.Type | ReportFilterFields.Status, "Work date"),
        new(MaintenanceUpcoming, "Upcoming Maintenance",
            "Every active schedule with its next due date, overdue first.",
            ViewPermission, ReportFilterFields.Department | ReportFilterFields.Location | ReportFilterFields.AsOf)
    ];

    public static ReportDefinition? Find(string? key) =>
        All.FirstOrDefault(r => string.Equals(r.Key, key, StringComparison.OrdinalIgnoreCase));
}
