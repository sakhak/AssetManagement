namespace AssetManagement.Application.Contracts.Onboarding;

public class DepreciationProfileDto
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Method { get; set; } = string.Empty;
    public int UsefulLifeMonths { get; set; }
    public decimal SalvagePercent { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class DepreciationScheduleRowDto
{
    public int Year { get; set; }
    public DateTime PeriodEnd { get; set; }
    public decimal Charge { get; set; }
    public decimal Accumulated { get; set; }
    public decimal BookValue { get; set; }
}

public class AssetDepreciationDto
{
    public int AssetId { get; set; }
    public string AssetNumber { get; set; } = string.Empty;
    public string AssetName { get; set; } = string.Empty;
    public string Currency { get; set; } = string.Empty;
    public int? ProfileId { get; set; }
    public string? ProfileCode { get; set; }
    public bool UsesDefaultLife { get; set; }
    public int UsefulLifeMonths { get; set; }
    public decimal SalvagePercent { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime AsOf { get; set; }
    public decimal Cost { get; set; }
    public decimal SalvageValue { get; set; }
    public decimal AnnualCharge { get; set; }
    public decimal AccumulatedDepreciation { get; set; }
    public decimal BookValue { get; set; }
    public bool FullyDepreciated { get; set; }
    public List<DepreciationScheduleRowDto> Schedule { get; set; } = [];
}

public class DepreciationTotalDto
{
    public string Currency { get; set; } = string.Empty;
    public int AssetCount { get; set; }
    public decimal Cost { get; set; }
    public decimal AccumulatedDepreciation { get; set; }
    public decimal BookValue { get; set; }
}

public class DepreciationGroupDto
{
    public string Currency { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string? ProfileCode { get; set; }
    public int AssetCount { get; set; }
    public decimal Cost { get; set; }
    public decimal AccumulatedDepreciation { get; set; }
    public decimal BookValue { get; set; }
}

public class DepreciationSummaryDto
{
    public DateTime AsOf { get; set; }
    public List<DepreciationTotalDto> Totals { get; set; } = [];
    public List<DepreciationGroupDto> Groups { get; set; } = [];
}
