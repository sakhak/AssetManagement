using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Common.Constants;
using AssetManagement.Application.Common.Messaging;
using AssetManagement.Application.Common.Models;
using AssetManagement.Application.Contracts;
using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Rules;
using MediatR;

namespace AssetManagement.Application.Features.Dashboard;

public sealed record GetDashboardQuery(DateTime? AsOf = null) : IQuery<Result<DashboardDto>>;

public sealed class GetDashboardQueryHandler(IUnitOfWork uow) : IRequestHandler<GetDashboardQuery, Result<DashboardDto>>
{
    public const int EndOfLifeWarningMonths = 6;
    private const int TopDepartments = 8;
    private const int RecentMovementCount = 8;

    private static readonly string[] OutOfService = [AssetStatus.Disposed, AssetStatus.Retired, AssetStatus.Lost];
    private static readonly string[] PendingApprovalStatuses = [MovementStatus.PendingApproval, ApprovalStatus.PendingApproval];

    public async Task<Result<DashboardDto>> Handle(GetDashboardQuery request, CancellationToken ct)
    {
        var asOf = request.AsOf ?? DateTime.Now;
        var assets = await uow.Assets.GetForDepreciationAsync(null, null, null, ct);
        var categories = (await uow.AssetCategories.GetAllAsync(false, null, ct)).ToDictionary(c => c.Id, c => c.Name);
        var maintenance = (await uow.Maintenance.GetActiveSchedulesWithAssetsAsync(null, null, ct))
            .Select(s => (s.AssetId, DueState: MaintenanceRules.DueState(s.NextDueDate, asOf, s.LeadDays)))
            .ToList();
        var inService = assets.Where(a => !OutOfService.Contains(a.Status)).ToList();

        var rows = inService.Select(a =>
        {
            var d = a.CalculateDepreciation(asOf);
            var life = a.UsefulLifeMonths ?? DepreciationCalculator.DefaultUsefulLifeMonths;
            var endOfLife = (a.DepreciationStartDate ?? a.PurchaseDate).AddMonths(life);
            return (Asset: a, Depreciation: d, EndOfLife: endOfLife);
        }).ToList();

        var dto = new DashboardDto
        {
            AsOf = asOf,
            TotalAssets = assets.Count,
            InServiceAssets = inService.Count,
            DisposedAssets = assets.Count(a => a.Status == AssetStatus.Disposed),
            FullyDepreciatedAssets = rows.Count(r => r.Depreciation.FullyDepreciated),
            NearingEndOfLifeAssets = rows.Count(r =>
                !r.Depreciation.FullyDepreciated && r.EndOfLife <= asOf.AddMonths(EndOfLifeWarningMonths)),
            MaintenanceOverdueAssets = maintenance.Where(m => m.DueState == MaintenanceDueState.Overdue).Select(m => m.AssetId).Distinct().Count(),
            MaintenanceDueSoonAssets = maintenance.Where(m => m.DueState == MaintenanceDueState.DueSoon).Select(m => m.AssetId).Distinct().Count(),
            Totals = rows.GroupBy(r => r.Asset.Currency).OrderBy(g => g.Key).Select(g => new DashboardCurrencyTotal
            {
                Currency = g.Key,
                AssetCount = g.Count(),
                Cost = g.Sum(r => r.Depreciation.Cost),
                Accumulated = g.Sum(r => r.Depreciation.Accumulated),
                BookValue = g.Sum(r => r.Depreciation.BookValue)
            }).ToList(),
            ByStatus = assets.GroupBy(a => a.Status).OrderByDescending(g => g.Count())
                .Select(g => new DashboardCountItem { Label = g.Key, Count = g.Count() }).ToList(),
            ByDepartment = assets.GroupBy(a => a.Department).OrderByDescending(g => g.Count()).Take(TopDepartments)
                .Select(g => new DashboardCountItem { Label = g.Key, Count = g.Count() }).ToList(),
            ByCategory = assets.GroupBy(a => a.CategoryId is { } id ? categories.GetValueOrDefault(id, "Unknown") : "Uncategorised")
                .OrderByDescending(g => g.Count()).Take(TopDepartments)
                .Select(g => new DashboardCountItem { Label = g.Key, Count = g.Count() }).ToList()
        };

        var counts = await uow.Movements.GetTypeStatusCountsAsync(ct);
        int Count(Func<MovementCount, bool> predicate) => counts.Where(predicate).Sum(c => c.Count);
        bool IsPendingApproval(MovementCount c) => c.Status is not null && PendingApprovalStatuses.Contains(c.Status);

        dto.MovementsPendingApproval = Count(c => IsPendingApproval(c) && c.Type != MovementType.Disposal);
        dto.DisposalsPendingApproval = Count(c => IsPendingApproval(c) && c.Type == MovementType.Disposal);
        dto.MovementsAwaitingDispatch = Count(c => c.Status == MovementStatus.Pending);
        dto.MovementsInTransit = Count(c => c.Status == MovementStatus.Dispatched);

        dto.RecentMovements = (await uow.Movements.GetRecentAsync(RecentMovementCount, ct))
            .Select(m => new DashboardMovementItem
            {
                Id = m.Id,
                AssetNumber = m.Asset?.AssetNumber ?? string.Empty,
                AssetName = m.Asset?.AssetName ?? string.Empty,
                MovementType = m.MovementType,
                Status = m.Status,
                From = m.SourceLocation,
                To = m.DestinationLocation,
                RequestDate = m.RequestDate
            }).ToList();

        dto.Alerts = BuildAlerts(dto);
        return Result<DashboardDto>.Success(dto, ApplicationConstants.MessageResponse.Got);
    }

    private static List<DashboardAlert> BuildAlerts(DashboardDto d)
    {
        var alerts = new List<DashboardAlert>
        {
            new() { Level = "danger", Count = d.MaintenanceOverdueAssets, Title = "Maintenance overdue",
                Detail = "Assets with a maintenance schedule that is past its due date.", Link = "/Maintenance/Index" },
            new() { Level = "warning", Count = d.MaintenanceDueSoonAssets, Title = "Maintenance due soon",
                Detail = "Assets whose scheduled maintenance falls inside its reminder window.", Link = "/Maintenance/Index" },
            new() { Level = "warning", Count = d.DisposalsPendingApproval, Title = "Disposals awaiting approval",
                Detail = "Disposal requests that need an approver.", Link = "/AssetMovements/Disposal/Index" },
            new() { Level = "warning", Count = d.MovementsPendingApproval, Title = "Movements awaiting approval",
                Detail = "Transfers and repairs sent to an approver.", Link = "/AssetMovements/Index" },
            new() { Level = "info", Count = d.MovementsAwaitingDispatch, Title = "Movements to dispatch",
                Detail = "Requested movements the custodian has not dispatched yet.", Link = "/AssetMovements/Index" },
            new() { Level = "info", Count = d.MovementsInTransit, Title = "Assets in transit",
                Detail = "Dispatched assets waiting for the receiver to scan and accept.", Link = "/AssetMovements/Index" },
            new() { Level = "warning", Count = d.NearingEndOfLifeAssets, Title = "Nearing end of life",
                Detail = $"Assets that reach the end of their useful life within {EndOfLifeWarningMonths} months.", Link = "/Assets/Index" },
            new() { Level = "info", Count = d.FullyDepreciatedAssets, Title = "Fully depreciated",
                Detail = "In-service assets with no book value left.", Link = "/Assets/Index" }
        };

        return alerts.Where(a => a.Count > 0).ToList();
    }
}
