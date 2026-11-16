namespace AssetManagement.Application.Contracts;

public class DashboardDto
{
    public DateTime AsOf { get; set; }

    public int TotalAssets { get; set; }
    public int InServiceAssets { get; set; }
    public int DisposedAssets { get; set; }

    public int FullyDepreciatedAssets { get; set; }
    public int NearingEndOfLifeAssets { get; set; }
    public int MaintenanceOverdueAssets { get; set; }
    public int MaintenanceDueSoonAssets { get; set; }

    public List<DashboardCurrencyTotal> Totals { get; set; } = [];
    public List<DashboardCountItem> ByStatus { get; set; } = [];
    public List<DashboardCountItem> ByDepartment { get; set; } = [];
    public List<DashboardCountItem> ByCategory { get; set; } = [];

    public int MovementsPendingApproval { get; set; }
    public int MovementsAwaitingDispatch { get; set; }
    public int MovementsInTransit { get; set; }
    public int DisposalsPendingApproval { get; set; }

    public List<DashboardMovementItem> RecentMovements { get; set; } = [];
    public List<DashboardAlert> Alerts { get; set; } = [];
}

public class DashboardCurrencyTotal
{
    public string Currency { get; set; } = string.Empty;
    public int AssetCount { get; set; }
    public decimal Cost { get; set; }
    public decimal Accumulated { get; set; }
    public decimal BookValue { get; set; }
    public decimal DepreciatedPercent => Cost <= 0 ? 0 : Math.Round(Accumulated / Cost * 100, 1);
}

public class DashboardCountItem
{
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class DashboardMovementItem
{
    public int Id { get; set; }
    public string AssetNumber { get; set; } = string.Empty;
    public string AssetName { get; set; } = string.Empty;
    public string? MovementType { get; set; }
    public string? Status { get; set; }
    public string? From { get; set; }
    public string? To { get; set; }
    public DateTime? RequestDate { get; set; }
}

public class DashboardAlert
{
    public string Level { get; set; } = "info";
    public string Title { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public int Count { get; set; }
    public string Link { get; set; } = string.Empty;
}
