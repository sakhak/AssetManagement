namespace AssetManagement.Application.Contracts;

public class MaintenanceScheduleDto
{
    public int Id { get; set; }
    public int AssetId { get; set; }
    public string AssetNumber { get; set; } = string.Empty;
    public string AssetName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int IntervalMonths { get; set; }
    public DateTime NextDueDate { get; set; }
    public int LeadDays { get; set; }
    public string Status { get; set; } = string.Empty;

    /// <summary>Overdue, DueSoon or Upcoming, relative to today.</summary>
    public string DueState { get; set; } = string.Empty;

    /// <summary>Negative when overdue.</summary>
    public int DaysUntilDue { get; set; }

    public DateTime? LastMaintenanceDate { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class MaintenanceRecordDto
{
    public int Id { get; set; }
    public int AssetId { get; set; }
    public string AssetNumber { get; set; } = string.Empty;
    public string AssetName { get; set; } = string.Empty;
    public int? ScheduleId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime PlannedDate { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? PerformedDate { get; set; }
    public string? PerformedBy { get; set; }
    public Guid? SupplierId { get; set; }
    public string? VendorName { get; set; }
    public decimal? Cost { get; set; }
    public string? Currency { get; set; }
    public string? Notes { get; set; }
    public bool TakesAssetOutOfService { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime UpdatedAt { get; set; }
}
