namespace AssetManagement.Domain.Rules;

public readonly record struct DepreciationResult(
    decimal Cost,
    decimal SalvageValue,
    decimal AnnualCharge,
    decimal Accumulated,
    decimal BookValue,
    bool FullyDepreciated);

public static class DepreciationCalculator
{
    public const int DefaultUsefulLifeMonths = 60;

    public static DepreciationResult Calculate(
        decimal cost, decimal salvagePercent, int usefulLifeMonths, DateTime startDate, DateTime asOf)
    {
        if (cost <= 0)
            return new DepreciationResult(Math.Max(cost, 0), 0, 0, 0, 0, true);

        var life = usefulLifeMonths > 0 ? usefulLifeMonths : DefaultUsefulLifeMonths;
        var lifeYears = life / 12.0;
        var salvage = Math.Round(cost * Math.Clamp(salvagePercent, 0, 100) / 100m, 2);
        var depreciable = cost - salvage;

        var ageYears = Math.Max((asOf - startDate).TotalDays / 365, 0);
        var fullyDepreciated = ageYears >= lifeYears;

        var accumulated = fullyDepreciated
            ? depreciable
            : Math.Round(depreciable * (decimal)(ageYears / lifeYears), 2);

        var annual = Math.Round(depreciable / (decimal)lifeYears, 2);

        return new DepreciationResult(cost, salvage, annual, accumulated, cost - accumulated, fullyDepreciated);
    }
}
