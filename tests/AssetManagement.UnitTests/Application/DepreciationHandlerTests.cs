using AssetManagement.Application.Features.Depreciation;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Enums;
using AssetManagement.UnitTests.Support;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.UnitTests.Application;

public class DepreciationHandlerTests
{
    [Fact]
    public async Task CreateProfile_NormalisesCode_AndRejectsDuplicates()
    {
        var (db, uow) = TestDb.CreateUow();
        var handler = new CreateDepreciationProfileCommandHandler(uow);

        var created = await handler.Handle(new CreateDepreciationProfileCommand(" it_equipment ", "IT", 36, 0, "me"), default);
        var duplicate = await handler.Handle(new CreateDepreciationProfileCommand("IT_EQUIPMENT", "IT again", 24, 0, "me"), default);

        created.Succeeded.Should().BeTrue();
        created.Data.Code.Should().Be("IT_EQUIPMENT");
        duplicate.Succeeded.Should().BeFalse();
        (await db.DepreciationProfiles.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task UpdateProfile_CanDeactivate()
    {
        var (db, uow) = TestDb.CreateUow();
        db.DepreciationProfiles.Add(new DepreciationProfile { Code = "A", Name = "A", UsefulLifeMonths = 12 });
        await db.SaveChangesAsync();
        var id = (await db.DepreciationProfiles.SingleAsync()).Id;

        var result = await new UpdateDepreciationProfileCommandHandler(uow)
            .Handle(new UpdateDepreciationProfileCommand(id, "A2", 24, 5, false, "me"), default);

        result.Data.Status.Should().Be("INACTIVE");
        (await new GetDepreciationProfilesQueryHandler(uow).Handle(new GetDepreciationProfilesQuery(), default)).Data.Should().BeEmpty();
    }

    [Fact]
    public async Task Assign_SetsSnapshotOnAsset()
    {
        var (db, uow) = TestDb.CreateUow();
        var profile = new DepreciationProfile { Code = "IT", Name = "IT", UsefulLifeMonths = 36, SalvagePercent = 0 };
        var asset = TestDb.NewAsset(cost: 1200);
        db.AddRange(profile, asset);
        await db.SaveChangesAsync();

        var result = await new AssignDepreciationProfileCommandHandler(uow)
            .Handle(new AssignDepreciationProfileCommand(asset.Id, profile.Id, null), default);

        result.Succeeded.Should().BeTrue();
        result.Data.UsefulLifeMonths.Should().Be(36);
        result.Data.UsesDefaultLife.Should().BeFalse();
        result.Data.ProfileCode.Should().Be("IT");
        var stored = await db.Assets.SingleAsync();
        stored.DepreciationProfileId.Should().Be(profile.Id);
        stored.UsefulLifeMonths.Should().Be(36);
    }

    [Fact]
    public async Task Assign_InactiveProfile_Fails()
    {
        var (db, uow) = TestDb.CreateUow();
        var profile = new DepreciationProfile { Code = "OLD", Name = "Old", UsefulLifeMonths = 36, Status = "INACTIVE" };
        var asset = TestDb.NewAsset();
        db.AddRange(profile, asset);
        await db.SaveChangesAsync();

        var result = await new AssignDepreciationProfileCommandHandler(uow)
            .Handle(new AssignDepreciationProfileCommand(asset.Id, profile.Id, null), default);

        result.Succeeded.Should().BeFalse();
    }

    [Fact]
    public async Task Assign_UnknownAsset_ReturnsNotFound()
    {
        var (_, uow) = TestDb.CreateUow();

        var result = await new AssignDepreciationProfileCommandHandler(uow)
            .Handle(new AssignDepreciationProfileCommand(404, 1, null), default);

        result.Status.Should().Be(HttpStatus.NotFound);
    }

    [Fact]
    public async Task AssetDepreciation_ScheduleAddsUpToDepreciableAmount()
    {
        var (db, uow) = TestDb.CreateUow();
        var asset = TestDb.NewAsset(cost: 1200, purchaseDate: new DateTime(2024, 1, 1));
        asset.UsefulLifeMonths = 30;
        asset.SalvagePercent = 10;
        asset.DepreciationStartDate = new DateTime(2024, 1, 1);
        db.Assets.Add(asset);
        await db.SaveChangesAsync();

        var result = await new GetAssetDepreciationQueryHandler(uow)
            .Handle(new GetAssetDepreciationQuery(asset.Id, new DateTime(2025, 1, 1)), default);

        var dto = result.Data;
        dto.Schedule.Should().HaveCount(3);
        dto.Schedule.Sum(r => r.Charge).Should().Be(1080m);
        dto.Schedule.Last().BookValue.Should().Be(120m);
        dto.SalvageValue.Should().Be(120m);
        dto.AccumulatedDepreciation.Should().BeApproximately(1080m * 12 / 30, 2m);
    }

    [Fact]
    public async Task AssetDepreciation_WithoutProfile_ReportsDefaultLife()
    {
        var (db, uow) = TestDb.CreateUow();
        var asset = TestDb.NewAsset();
        db.Assets.Add(asset);
        await db.SaveChangesAsync();

        var result = await new GetAssetDepreciationQueryHandler(uow)
            .Handle(new GetAssetDepreciationQuery(asset.Id), default);

        result.Data.UsesDefaultLife.Should().BeTrue();
        result.Data.UsefulLifeMonths.Should().Be(60);
        result.Data.Schedule.Should().HaveCount(5);
    }

    [Fact]
    public async Task Summary_GroupsByCurrency_AndHonoursFilters()
    {
        var (db, uow) = TestDb.CreateUow();
        var asOf = new DateTime(2026, 1, 1);

        Asset Make(string currency, string department, decimal cost)
        {
            var a = TestDb.NewAsset(cost: cost, purchaseDate: new DateTime(2025, 1, 1));
            a.Currency = currency;
            a.Department = department;
            a.UsefulLifeMonths = 60;
            a.DepreciationStartDate = new DateTime(2025, 1, 1);
            return a;
        }

        var deleted = Make("USD", "IT", 5000);
        deleted.Deleted = 1;
        db.Assets.AddRange(Make("USD", "IT", 1000), Make("USD", "HR", 2000), Make("KHR", "IT", 4000000), deleted);
        await db.SaveChangesAsync();

        var all = (await new GetDepreciationSummaryQueryHandler(uow)
            .Handle(new GetDepreciationSummaryQuery(null, null, null, asOf), default)).Data;
        var it = (await new GetDepreciationSummaryQueryHandler(uow)
            .Handle(new GetDepreciationSummaryQuery("IT", null, null, asOf), default)).Data;

        all.Totals.Should().HaveCount(2);
        var usd = all.Totals.Single(t => t.Currency == "USD");
        usd.AssetCount.Should().Be(2);
        usd.Cost.Should().Be(3000m);
        usd.AccumulatedDepreciation.Should().Be(600m);
        usd.BookValue.Should().Be(2400m);
        all.Groups.Should().HaveCount(3);
        it.Totals.Sum(t => t.AssetCount).Should().Be(2);
    }
}
