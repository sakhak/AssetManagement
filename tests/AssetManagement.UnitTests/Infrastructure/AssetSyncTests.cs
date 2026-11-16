using AssetManagement.UnitTests.Support;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.UnitTests.Infrastructure;

public class AssetSyncTests
{
    [Fact]
    public async Task SavingAnAsset_AlwaysMovesUpdatedAt()
    {
        var (db, _) = TestDb.CreateUow();
        var asset = TestDb.NewAsset();
        asset.UpdatedAt = new DateTime(2020, 1, 1);
        db.Assets.Add(asset);
        await db.SaveChangesAsync();
        asset.UpdatedAt.Should().BeAfter(new DateTime(2020, 1, 1), "an added asset is stamped");

        asset.UpdatedAt = new DateTime(2020, 1, 1);
        asset.Status = "Maintenance";
        await db.SaveChangesAsync();

        (await db.Assets.SingleAsync()).UpdatedAt.Should().BeAfter(new DateTime(2020, 1, 1), "a status change from a movement flow must reach syncing clients");
    }

    [Fact]
    public async Task UpdatedSince_ReturnsChangedAndDeletedAssets_ButNotUntouchedOnes()
    {
        var (db, uow) = TestDb.CreateUow();
        var old = TestDb.NewAsset(); old.AssetNumber = "OLD";
        var changed = TestDb.NewAsset(); changed.AssetNumber = "CHANGED";
        var removed = TestDb.NewAsset(); removed.AssetNumber = "REMOVED";
        db.Assets.AddRange(old, changed, removed);
        await db.SaveChangesAsync();

        var cut = DateTime.Now.AddMilliseconds(500);
        await Task.Delay(800);
        changed.Location = "Branch";
        removed.Deleted = 1;
        await db.SaveChangesAsync();

        var full = await uow.Assets.GetPagedAsync(null, null, 1, 50, null, default);
        var sync = await uow.Assets.GetPagedAsync(null, null, 1, 50, cut, default);

        full.Items.Select(a => a.AssetNumber).Should().BeEquivalentTo("OLD", "CHANGED");
        sync.Items.Select(a => a.AssetNumber).Should().BeEquivalentTo("CHANGED", "REMOVED");
        sync.Items.Single(a => a.AssetNumber == "REMOVED").Deleted.Should().Be(1);
    }
}
