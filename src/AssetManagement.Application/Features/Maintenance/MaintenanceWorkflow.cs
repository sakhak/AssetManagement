using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Contracts;
using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Enums;
using AssetManagement.Domain.Rules;

namespace AssetManagement.Application.Features.Maintenance;

internal static class MaintenanceDtoFactory
{
    public static MaintenanceScheduleDto ToDto(MaintenanceSchedule s, DateTime today) => new()
    {
        Id = s.Id,
        AssetId = s.AssetId,
        AssetNumber = s.Asset?.AssetNumber ?? string.Empty,
        AssetName = s.Asset?.AssetName ?? string.Empty,
        Department = s.Asset?.Department ?? string.Empty,
        Location = s.Asset?.Location ?? string.Empty,
        Title = s.Title,
        IntervalMonths = s.IntervalMonths,
        NextDueDate = s.NextDueDate,
        LeadDays = s.LeadDays,
        Status = s.Status,
        DueState = MaintenanceRules.DueState(s.NextDueDate, today, s.LeadDays),
        DaysUntilDue = MaintenanceRules.DaysUntilDue(s.NextDueDate, today),
        LastMaintenanceDate = s.Asset?.LastMaintenanceDate,
        UpdatedAt = s.UpdatedAt ?? s.CreatedAt
    };

    public static MaintenanceRecordDto ToDto(MaintenanceRecord r) => new()
    {
        Id = r.Id,
        AssetId = r.AssetId,
        AssetNumber = r.Asset?.AssetNumber ?? string.Empty,
        AssetName = r.Asset?.AssetName ?? string.Empty,
        ScheduleId = r.ScheduleId,
        Type = r.Type,
        Title = r.Title,
        Status = r.Status,
        PlannedDate = r.PlannedDate,
        StartedAt = r.StartedAt,
        PerformedDate = r.PerformedDate,
        PerformedBy = r.PerformedBy,
        SupplierId = r.SupplierId,
        VendorName = r.VendorName,
        Cost = r.Cost,
        Currency = r.Currency,
        Notes = r.Notes,
        TakesAssetOutOfService = r.TakesAssetOutOfService,
        CreatedAt = r.CreatedAt,
        CreatedBy = r.CreatedBy,
        UpdatedAt = r.UpdatedAt ?? r.CreatedAt
    };
}

internal static class MaintenanceWorkflow
{
    /// <summary>An unknown or inactive supplier is rejected; the supplier name fills the vendor name when none was typed.</summary>
    public static async Task<(string? Error, string? VendorName)> ResolveVendorAsync(
        IUnitOfWork uow, Guid? supplierId, string? vendorName, CancellationToken ct)
    {
        var typed = string.IsNullOrWhiteSpace(vendorName) ? null : vendorName.Trim();
        if (supplierId is not { } id) return (null, typed);

        var supplier = await uow.Suppliers.FindAsync(id, ct);
        if (supplier is null || supplier.Status != BaseStatus.Active)
            return ("The supplier was not found or is not active.", null);

        return (null, typed ?? supplier.FullName);
    }

    public static void AppendNotes(MaintenanceRecord record, string? notes)
    {
        if (string.IsNullOrWhiteSpace(notes)) return;
        record.Notes = string.IsNullOrEmpty(record.Notes) ? notes.Trim() : record.Notes + Environment.NewLine + notes.Trim();
    }

    /// <summary>Puts the asset back in the state it had before work started, when the work took it out of service.</summary>
    public static void RestoreAssetStatus(MaintenanceRecord record, Asset asset)
    {
        if (!record.TakesAssetOutOfService || record.StartedAt is null) return;
        if (asset.Status != AssetStatus.Maintenance) return;

        asset.Status = record.PreviousAssetStatus ?? AssetStatus.InUse;
    }

    public static void ApplyCompletion(
        MaintenanceRecord record, Asset asset, MaintenanceSchedule? schedule, DateTime performedDate,
        string? performedBy, decimal? cost, string? currency, string? notes, string? by, DateTime now)
    {
        RestoreAssetStatus(record, asset);

        record.Status = MaintenanceStatus.Done;
        record.PerformedDate = performedDate.Date;
        record.PerformedBy = string.IsNullOrWhiteSpace(performedBy) ? by : performedBy.Trim();
        record.Cost = cost;
        record.Currency = cost is null ? null : string.IsNullOrWhiteSpace(currency) ? asset.Currency : currency.Trim().ToUpperInvariant();
        AppendNotes(record, notes);
        record.UpdatedAt = now;
        record.UpdatedBy = by;

        if (asset.LastMaintenanceDate is null || performedDate.Date > asset.LastMaintenanceDate.Value.Date)
            asset.LastMaintenanceDate = performedDate.Date;

        if (schedule is null) return;

        var next = MaintenanceRules.NextDue(performedDate, schedule.IntervalMonths);
        if (next > schedule.NextDueDate)
        {
            schedule.NextDueDate = next;
            schedule.UpdatedAt = now;
            schedule.UpdatedBy = by;
        }
    }
}
