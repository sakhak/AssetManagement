using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssetManagement.Domain.Entities;

[Table("MAINTENANCE_SCHEDULE")]
public class MaintenanceSchedule
{
    [Key]
    [Column("ID")]
    public int Id { get; set; }

    [Column("ASSET_ID")]
    public int AssetId { get; set; }

    public Asset? Asset { get; set; }

    [Column("TITLE")]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Column("INTERVAL_MONTHS")]
    public int IntervalMonths { get; set; }

    [Column("NEXT_DUE_DATE")]
    public DateTime NextDueDate { get; set; }

    /// <summary>How many days before the due date the schedule shows as "due soon".</summary>
    [Column("LEAD_DAYS")]
    public int LeadDays { get; set; } = 14;

    [Column("STATUS")]
    [StringLength(20)]
    public string Status { get; set; } = Constants.StatusCode.Active;

    [Column("CREATED_AT")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [Column("CREATED_BY")]
    [StringLength(100)]
    public string? CreatedBy { get; set; }

    [Column("UPDATED_AT")]
    public DateTime? UpdatedAt { get; set; }

    [Column("UPDATED_BY")]
    [StringLength(100)]
    public string? UpdatedBy { get; set; }
}
