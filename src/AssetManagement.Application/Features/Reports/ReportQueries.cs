using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Abstractions.Services;
using AssetManagement.Application.Common.Constants;
using AssetManagement.Application.Common.Messaging;
using AssetManagement.Application.Common.Models;
using AssetManagement.Application.Contracts.Reports;
using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Entities;
using MediatR;
using static AssetManagement.Application.Contracts.Reports.ReportColumnKind;

namespace AssetManagement.Application.Features.Reports;

public sealed record GetReportQuery(string Key, ReportFilter Filter, string? RequestedBy = null) : IQuery<Result<ReportDocument>>;

public sealed class GetReportQueryHandler(IUnitOfWork uow) : IRequestHandler<GetReportQuery, Result<ReportDocument>>
{
    public async Task<Result<ReportDocument>> Handle(GetReportQuery request, CancellationToken ct)
    {
        var definition = ReportCatalog.Find(request.Key);
        if (definition is null)
            return Result<ReportDocument>.NotFound(ApplicationConstants.MessageResponse.NotFound);

        var filter = request.Filter;
        var document = new ReportDocument
        {
            Key = definition.Key,
            Title = definition.Title,
            GeneratedAt = DateTime.Now,
            GeneratedBy = request.RequestedBy ?? string.Empty,
            Parameters = DescribeFilter(definition, filter, await CategoryNameAsync(filter.CategoryId, ct))
        };

        document.Tables = definition.Key switch
        {
            ReportCatalog.AssetRegister => await AssetRegisterAsync(filter, ct),
            ReportCatalog.Depreciation => await DepreciationAsync(filter, ct),
            ReportCatalog.Movements => await MovementsAsync(filter, ct),
            ReportCatalog.Disposals => await DisposalsAsync(filter, ct),
            ReportCatalog.MaintenanceHistory => await MaintenanceHistoryAsync(filter, ct),
            ReportCatalog.MaintenanceUpcoming => await MaintenanceUpcomingAsync(filter, ct),
            _ => []
        };

        return Result<ReportDocument>.Success(document, ApplicationConstants.MessageResponse.Got);
    }

    private static List<KeyValuePair<string, string>> DescribeFilter(ReportDefinition definition, ReportFilter f, string? categoryName)
    {
        var parameters = new List<KeyValuePair<string, string>>();
        void Add(string name, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value)) parameters.Add(new(name, value));
        }

        if (definition.Filters.HasFlag(ReportFilterFields.DateRange))
            Add(definition.DateRangeLabel, (f.From, f.To) switch
            {
                (null, null) => null,
                ({ } from, { } to) => $"{from:dd MMM yyyy} – {to:dd MMM yyyy}",
                ({ } from, null) => $"from {from:dd MMM yyyy}",
                (null, { } to) => $"up to {to:dd MMM yyyy}"
            });
        if (definition.Filters.HasFlag(ReportFilterFields.AsOf)) Add("As of", (f.AsOf ?? DateTime.Today).ToString("dd MMM yyyy"));
        Add("Department", f.Department);
        Add("Location", f.Location);
        Add("Status", f.Status);
        Add("Category", categoryName);
        Add("Type", f.Type);
        return parameters;
    }

    private async Task<List<ReportTable>> AssetRegisterAsync(ReportFilter f, CancellationToken ct)
    {
        var asOf = f.AsOf ?? DateTime.Now;
        var assets = await uow.Assets.GetForRegisterAsync(f.Department, f.Location, f.Status, f.From, f.To, f.CategoryId, ct);
        var profiles = await ProfileCodesAsync(ct);
        var categories = (await uow.AssetCategories.GetAllAsync(false, null, ct)).ToDictionary(c => c.Id, c => c.Name);

        var rows = assets.Select(a =>
        {
            var d = a.CalculateDepreciation(asOf);
            return (Asset: a, D: d);
        }).ToList();

        var table = new ReportTable
        {
            Name = "Asset Register",
            Columns =
            [
                new("Asset No."), new("Asset Name"), new("Department"), new("Location"), new("Status"), new("Category"),
                new("Purchase Date", Date), new("Profile"), new("Currency"),
                new("Cost", Money), new("Accumulated Depreciation", Money), new("Book Value", Money)
            ],
            Rows = rows.Select(r => new object?[]
            {
                r.Asset.AssetNumber, r.Asset.AssetName, r.Asset.Department, r.Asset.Location, r.Asset.Status,
                r.Asset.CategoryId is { } cid ? categories.GetValueOrDefault(cid) : null,
                r.Asset.PurchaseDate, ProfileCode(profiles, r.Asset), r.Asset.Currency,
                r.D.Cost, r.D.Accumulated, r.D.BookValue
            }).ToList(),
            TotalRows = rows.GroupBy(r => r.Asset.Currency).OrderBy(g => g.Key).Select(g => new object?[]
            {
                $"Total ({g.Count()} assets)", null, null, null, null, null, null, null, g.Key,
                g.Sum(x => x.D.Cost), g.Sum(x => x.D.Accumulated), g.Sum(x => x.D.BookValue)
            }).ToList()
        };

        return [table];
    }

    private async Task<List<ReportTable>> DepreciationAsync(ReportFilter f, CancellationToken ct)
    {
        var asOf = f.AsOf ?? DateTime.Now;
        var assets = await uow.Assets.GetForDepreciationAsync(f.Department, f.Location, f.ProfileId, ct);
        var profiles = await ProfileCodesAsync(ct);

        var rows = assets.Select(a => (Asset: a, D: a.CalculateDepreciation(asOf), Profile: ProfileCode(profiles, a))).ToList();

        var totals = new ReportTable
        {
            Name = "Totals",
            Columns = [new("Currency"), new("Assets", Integer), new("Cost", Money), new("Accumulated Depreciation", Money), new("Book Value", Money), new("Depreciated", Percent)],
            Rows = rows.GroupBy(r => r.Asset.Currency).OrderBy(g => g.Key).Select(g =>
            {
                var cost = g.Sum(x => x.D.Cost);
                var acc = g.Sum(x => x.D.Accumulated);
                return new object?[] { g.Key, g.Count(), cost, acc, g.Sum(x => x.D.BookValue), cost <= 0 ? 0m : acc / cost };
            }).ToList()
        };

        var groups = new ReportTable
        {
            Name = "By Department",
            Columns = [new("Currency"), new("Department"), new("Profile"), new("Assets", Integer), new("Cost", Money), new("Accumulated Depreciation", Money), new("Book Value", Money)],
            Rows = rows.GroupBy(r => new { r.Asset.Currency, r.Asset.Department, r.Profile })
                .OrderBy(g => g.Key.Currency).ThenBy(g => g.Key.Department).ThenBy(g => g.Key.Profile)
                .Select(g => new object?[]
                {
                    g.Key.Currency, g.Key.Department, g.Key.Profile ?? "Default", g.Count(),
                    g.Sum(x => x.D.Cost), g.Sum(x => x.D.Accumulated), g.Sum(x => x.D.BookValue)
                }).ToList()
        };

        var detail = new ReportTable
        {
            Name = "Detail",
            Columns =
            [
                new("Asset No."), new("Asset Name"), new("Department"), new("Profile"), new("Start Date", Date),
                new("Life (months)", Integer), new("Currency"), new("Cost", Money), new("Annual Charge", Money),
                new("Accumulated Depreciation", Money), new("Book Value", Money), new("Fully Depreciated")
            ],
            Rows = rows.OrderBy(r => r.Asset.AssetNumber).Select(r => new object?[]
            {
                r.Asset.AssetNumber, r.Asset.AssetName, r.Asset.Department, r.Profile ?? "Default",
                r.Asset.DepreciationStartDate ?? r.Asset.PurchaseDate,
                r.Asset.UsefulLifeMonths ?? Domain.Rules.DepreciationCalculator.DefaultUsefulLifeMonths,
                r.Asset.Currency, r.D.Cost, r.D.AnnualCharge, r.D.Accumulated, r.D.BookValue, r.D.FullyDepreciated ? "Yes" : "No"
            }).ToList()
        };

        return [totals, groups, detail];
    }

    private async Task<List<ReportTable>> MovementsAsync(ReportFilter f, CancellationToken ct)
    {
        var movements = await uow.Movements.GetForReportAsync(f.From, f.To, f.Type, f.Status, ct);

        var table = new ReportTable
        {
            Name = "Movement Log",
            Columns =
            [
                new("Request Date", Date), new("Asset No."), new("Asset Name"), new("Type"), new("From"), new("To"),
                new("Current Custodian"), new("New Custodian"), new("Status"), new("Dispatched", Date), new("Accepted", Date),
                new("Approval Required"), new("Approved By"), new("Approval Date", Date), new("Tracking Code")
            ],
            Rows = movements.Select(m => new object?[]
            {
                m.RequestDate, m.Asset?.AssetNumber, m.Asset?.AssetName, m.MovementType, m.SourceLocation, m.DestinationLocation,
                m.CurrentCustodian, m.NewCustodian, m.Status, m.DispatchDate, m.AcceptanceDate,
                m.ApprovalRequired ? "Yes" : "No", m.ApprovedBy, m.ApprovalDate, m.TrackingCode
            }).ToList(),
            TotalRows = movements.GroupBy(m => m.MovementType ?? "-").OrderBy(g => g.Key).Select(g => new object?[]
            {
                $"{g.Count()} x {g.Key}"
            }).ToList()
        };

        return [table];
    }

    private async Task<List<ReportTable>> DisposalsAsync(ReportFilter f, CancellationToken ct)
    {
        var disposals = await uow.DisposalRecords.GetForReportAsync(f.From, f.To, f.Status, ct);

        var table = new ReportTable
        {
            Name = "Disposals",
            Columns =
            [
                new("Asset No."), new("Asset Name"), new("Currency"), new("Method"), new("Reason"),
                new("Book Value", Money), new("Disposal Value", Money), new("Gain / Loss", Money), new("Disposed To"),
                new("Disposal Date", Date), new("Status"), new("Approved By"), new("Approval Date", Date), new("Certificate")
            ],
            Rows = disposals.Select(d => new object?[]
            {
                d.Asset?.AssetNumber, d.Asset?.AssetName, d.Asset?.Currency, d.DisposalMethod, d.ReasonForDisposal,
                d.BookValue, d.DisposalValue, (d.DisposalValue ?? 0) - (d.BookValue ?? 0), d.DisposedTo,
                d.DisposalDate, d.Status, d.ApprovedBy, d.ApprovalDate, d.HasDisposalCertificate ? "Yes" : "No"
            }).ToList(),
            TotalRows = disposals.GroupBy(d => d.Asset?.Currency ?? "-").OrderBy(g => g.Key).Select(g => new object?[]
            {
                $"Total ({g.Count()})", null, g.Key, null, null,
                g.Sum(x => x.BookValue ?? 0), g.Sum(x => x.DisposalValue ?? 0), g.Sum(x => (x.DisposalValue ?? 0) - (x.BookValue ?? 0))
            }).ToList()
        };

        return [table];
    }

    private async Task<List<ReportTable>> MaintenanceHistoryAsync(ReportFilter f, CancellationToken ct)
    {
        var records = await uow.Maintenance.GetRecordsForReportAsync(f.From, f.To, f.Type, f.Status, ct);

        var table = new ReportTable
        {
            Name = "Maintenance History",
            Columns =
            [
                new("Date", Date), new("Asset No."), new("Asset Name"), new("Department"), new("Type"), new("Work"), new("Status"),
                new("Performed By"), new("Vendor"), new("Currency"), new("Cost", Money), new("Notes")
            ],
            Rows = records.Select(r => new object?[]
            {
                r.PerformedDate ?? r.PlannedDate, r.Asset?.AssetNumber, r.Asset?.AssetName, r.Asset?.Department, r.Type, r.Title, r.Status,
                r.PerformedBy, r.VendorName, r.Currency, r.Cost, r.Notes
            }).ToList(),
            TotalRows = records.Where(r => r.Cost.HasValue && r.Status == MaintenanceStatus.Done)
                .GroupBy(r => r.Currency ?? "-").OrderBy(g => g.Key).Select(g => new object?[]
                {
                    $"Total ({g.Count()} records)", null, null, null, null, null, null, null, null, g.Key, g.Sum(x => x.Cost ?? 0)
                }).ToList()
        };

        return [table];
    }

    private async Task<List<ReportTable>> MaintenanceUpcomingAsync(ReportFilter f, CancellationToken ct)
    {
        var today = (f.AsOf ?? DateTime.Now).Date;
        var schedules = await uow.Maintenance.GetActiveSchedulesWithAssetsAsync(f.Department, f.Location, ct);

        var table = new ReportTable
        {
            Name = "Upcoming Maintenance",
            Columns =
            [
                new("Asset No."), new("Asset Name"), new("Department"), new("Location"), new("Work"), new("Every (months)", Integer),
                new("Next Due", Date), new("Days Until Due", Integer), new("State"), new("Last Maintenance", Date)
            ],
            Rows = schedules.OrderBy(s => s.NextDueDate).ThenBy(s => s.Asset!.AssetNumber).Select(s => new object?[]
            {
                s.Asset!.AssetNumber, s.Asset.AssetName, s.Asset.Department, s.Asset.Location, s.Title, s.IntervalMonths,
                s.NextDueDate, Domain.Rules.MaintenanceRules.DaysUntilDue(s.NextDueDate, today),
                Domain.Rules.MaintenanceRules.DueState(s.NextDueDate, today, s.LeadDays), s.Asset.LastMaintenanceDate
            }).ToList()
        };

        return [table];
    }

    private async Task<string?> CategoryNameAsync(int? categoryId, CancellationToken ct) =>
        categoryId is { } id ? (await uow.AssetCategories.FindAsync(id, ct))?.Name : null;

    private async Task<Dictionary<int, string>> ProfileCodesAsync(CancellationToken ct) =>
        (await uow.DepreciationProfiles.GetAllAsync(activeOnly: false, ct)).ToDictionary(p => p.Id, p => p.Code);

    private static string? ProfileCode(Dictionary<int, string> profiles, Asset asset) =>
        asset.DepreciationProfileId is { } id ? profiles.GetValueOrDefault(id) : null;
}
