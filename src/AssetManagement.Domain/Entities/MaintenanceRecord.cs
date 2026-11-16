using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using AssetManagement.Domain.Constants;

namespace AssetManagement.Domain.Entities;

[Table("MAINTENANCE_RECORD")]
public class MaintenanceRecord
{
    [Key]
    [Column("ID")]
    public int Id { get; set; }

    [Column("ASSET_ID")]
    public int AssetId { get; set; }

    public Asset? Asset { get; set; }

    [Column("SCHEDULE_ID")]
    public int? ScheduleId { get; set; }

    /// <summary>Set when this row was written by completing a repair, so the same repair is never recorded twice.</summary>
    [Column("REPAIR_RECORD_ID")]
    public int? RepairRecordId { get; set; }

    [Column("TYPE")]
    [StringLength(20)]
    public string Type { get; set; } = MaintenanceType.Preventive;

    [Column("TITLE")]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Column("STATUS")]
    [StringLength(20)]
    public string Status { get; set; } = MaintenanceStatus.Planned;

    [Column("PLANNED_DATE")]
    public DateTime PlannedDate { get; set; }

    [Column("STARTED_AT")]
    public DateTime? StartedAt { get; set; }

    [Column("PERFORMED_DATE")]
    public DateTime? PerformedDate { get; set; }

    [Column("PERFORMED_BY")]
    [StringLength(200)]
    public string? PerformedBy { get; set; }

    [Column("SUPPLIER_ID")]
    public Guid? SupplierId { get; set; }

    [Column("VENDOR_NAME")]
    [StringLength(250)]
    public string? VendorName { get; set; }

    [Column("COST")]
    public decimal? Cost { get; set; }

    [Column("CURRENCY")]
    [StringLength(10)]
    public string? Currency { get; set; }

    [Column("NOTES")]
    [StringLength(2000)]
    public string? Notes { get; set; }

    /// <summary>While in progress the asset status is Maintenance; it is restored on completion or cancel.</summary>
    [Column("OUT_OF_SERVICE", TypeName = "NUMBER(1)")]
    public bool TakesAssetOutOfService { get; set; }

    [Column("PREVIOUS_ASSET_STATUS")]
    [StringLength(150)]
    public string? PreviousAssetStatus { get; set; }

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

    public bool IsOpen => Status is MaintenanceStatus.Planned or MaintenanceStatus.InProgress;
}
