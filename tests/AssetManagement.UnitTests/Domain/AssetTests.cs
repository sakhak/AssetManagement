using AssetManagement.UnitTests.Support;

namespace AssetManagement.UnitTests.Domain;

public class AssetTests
{
    [Fact]
    public void BookValue_IsZero_WhenCostIsZero() =>
        TestDb.NewAsset(cost: 0).CalculateBookValue().Should().Be(0);

    [Fact]
    public void BookValue_IsZero_WhenOlderThanUsefulLife() =>
        TestDb.NewAsset(purchaseDate: DateTime.Now.AddYears(-6)).CalculateBookValue().Should().Be(0);

    [Fact]
    public void BookValue_IsStraightLine_OverFiveYears()
    {
        var asset = TestDb.NewAsset(cost: 1000, purchaseDate: DateTime.Now.AddDays(-365 * 2));

        asset.CalculateBookValue().Should().BeApproximately(600m, 1m);
    }
}
