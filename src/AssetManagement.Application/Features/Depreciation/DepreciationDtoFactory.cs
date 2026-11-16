using AssetManagement.Application.Contracts.Onboarding;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Rules;

namespace AssetManagement.Application.Features.Depreciation;

internal static class DepreciationDtoFactory
{
    public static DepreciationProfileDto ToDto(DepreciationProfile profile) => new()
    {
        Id = profile.Id,
        Code = profile.Code,
        Name = profile.Name,
        Method = profile.Method,
        UsefulLifeMonths = profile.UsefulLifeMonths,
        SalvagePercent = profile.SalvagePercent,
        Status = profile.Status
    };

    public static AssetDepreciationDto ToDto(Asset asset, DepreciationProfile? profile, DateTime asOf)
    {
        var life = asset.UsefulLifeMonths ?? DepreciationCalculator.DefaultUsefulLifeMonths;
        var salvagePercent = asset.SalvagePercent ?? 0;
        var start = asset.DepreciationStartDate ?? asset.PurchaseDate;
        var result = asset.CalculateDepreciation(asOf);

        return new AssetDepreciationDto
        {
            AssetId = asset.Id,
            AssetNumber = asset.AssetNumber,
            AssetName = asset.AssetName,
            Currency = asset.Currency,
            ProfileId = asset.DepreciationProfileId,
            ProfileCode = profile?.Code,
            UsesDefaultLife = asset.UsefulLifeMonths is null,
            UsefulLifeMonths = life,
            SalvagePercent = salvagePercent,
            StartDate = start,
            AsOf = asOf,
            Cost = result.Cost,
            SalvageValue = result.SalvageValue,
            AnnualCharge = result.AnnualCharge,
            AccumulatedDepreciation = result.Accumulated,
            BookValue = result.BookValue,
            FullyDepreciated = result.FullyDepreciated,
            Schedule = BuildSchedule(asset.PurchaseCost, salvagePercent, life, start)
        };
    }

    private static List<DepreciationScheduleRowDto> BuildSchedule(decimal cost, decimal salvagePercent, int lifeMonths, DateTime start)
    {
        var rows = new List<DepreciationScheduleRowDto>();
        if (cost <= 0) return rows;

        var years = (int)Math.Ceiling(lifeMonths / 12.0);
        decimal previous = 0;

        for (var year = 1; year <= years; year++)
        {
            var isLast = year == years;
            var periodEnd = start.AddMonths(Math.Min(year * 12, lifeMonths));
            var at = isLast ? start.AddYears(200) : periodEnd;
            var result = DepreciationCalculator.Calculate(cost, salvagePercent, lifeMonths, start, at);

            rows.Add(new DepreciationScheduleRowDto
            {
                Year = year,
                PeriodEnd = periodEnd,
                Charge = result.Accumulated - previous,
                Accumulated = result.Accumulated,
                BookValue = result.BookValue
            });
            previous = result.Accumulated;
        }

        return rows;
    }
}
