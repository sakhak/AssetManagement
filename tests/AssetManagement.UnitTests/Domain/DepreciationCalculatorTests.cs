using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Rules;
using AssetManagement.UnitTests.Support;

namespace AssetManagement.UnitTests.Domain;

public class DepreciationCalculatorTests
{
    private static readonly DateTime Start = new(2025, 1, 1);

    [Fact]
    public void BrdExample_1200Over3Years_Is400PerYear()
    {
        var result = DepreciationCalculator.Calculate(1200, 0, 36, Start, Start.AddDays(365));

        result.AnnualCharge.Should().Be(400m);
        result.Accumulated.Should().Be(400m);
        result.BookValue.Should().Be(800m);
        result.FullyDepreciated.Should().BeFalse();
    }

    [Fact]
    public void AfterUsefulLife_IsFullyDepreciated()
    {
        var result = DepreciationCalculator.Calculate(1200, 0, 36, Start, Start.AddYears(3).AddDays(5));

        result.Accumulated.Should().Be(1200m);
        result.BookValue.Should().Be(0m);
        result.FullyDepreciated.Should().BeTrue();
    }

    [Fact]
    public void Salvage_IsKeptAsFloor()
    {
        var result = DepreciationCalculator.Calculate(1000, 10, 60, Start, Start.AddYears(10));

        result.SalvageValue.Should().Be(100m);
        result.Accumulated.Should().Be(900m);
        result.BookValue.Should().Be(100m);
    }

    [Fact]
    public void StartInFuture_HasNoDepreciationYet()
    {
        var result = DepreciationCalculator.Calculate(1000, 0, 60, Start.AddYears(1), Start);

        result.Accumulated.Should().Be(0m);
        result.BookValue.Should().Be(1000m);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void NoCost_MeansNothingToDepreciate(decimal cost)
    {
        var result = DepreciationCalculator.Calculate(cost, 0, 60, Start, Start.AddYears(1));

        result.BookValue.Should().Be(0m);
        result.Accumulated.Should().Be(0m);
    }

    [Fact]
    public void InvalidLife_FallsBackToDefault()
    {
        var result = DepreciationCalculator.Calculate(1000, 0, 0, Start, Start.AddDays(365));

        result.Accumulated.Should().Be(200m);
    }

    [Fact]
    public void AssetWithoutProfile_KeepsLegacyFiveYearRule()
    {
        var asset = TestDb.NewAsset(cost: 1000, purchaseDate: DateTime.Now.AddDays(-365 * 2));

        asset.CalculateBookValue().Should().BeApproximately(600m, 1m);
        asset.UsefulLifeMonths.Should().BeNull();
    }

    [Fact]
    public void ApplyProfile_CopiesSnapshot_ThatLaterProfileEditsDoNotChange()
    {
        var profile = new DepreciationProfile { Id = 7, Code = "IT", UsefulLifeMonths = 36, SalvagePercent = 10 };
        var asset = TestDb.NewAsset();

        asset.ApplyDepreciationProfile(profile, null);
        profile.UsefulLifeMonths = 12;

        asset.DepreciationProfileId.Should().Be(7);
        asset.UsefulLifeMonths.Should().Be(36);
        asset.SalvagePercent.Should().Be(10);
        asset.DepreciationStartDate.Should().Be(asset.PurchaseDate);
    }

    [Fact]
    public void BookValue_Uses_AssetSnapshotAndStartDate()
    {
        var asset = TestDb.NewAsset(cost: 1200, purchaseDate: Start.AddYears(-10));
        asset.UsefulLifeMonths = 36;
        asset.DepreciationStartDate = Start;

        asset.CalculateBookValue(Start.AddDays(365)).Should().Be(800m);
    }
}
