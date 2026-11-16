using AssetManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.UnitTests.Infrastructure;

public class AssetSummarySqlTests
{
    [Fact]
    public void BuildSql_UsesMappedTableAndColumnNames()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseOracle("User Id=x;Password=y;Data Source=z").Options;
        using var db = new AppDbContext(options);

        var sql = DapperAssetSummaryReader.BuildSql(db.Model);

        sql.Should().Contain("FROM \"ASSETS\"");
        sql.Should().Contain("\"PurchaseCost\"").And.Contain("\"Currency\"").And.Contain("\"Status\"");
        sql.Should().Contain("AS TotalAssetsKhr").And.Contain("AS TotalAssetsDisposal").And.Contain("AS TotalAssetsDeleted");
    }
}
