using AssetManagement.Application.Common;
using AssetManagement.Application.Contracts.Onboarding;
using AssetManagement.Application.Contracts.Reports;
using AssetManagement.Application.Features.Assets;
using AssetManagement.Application.Features.Categories;
using AssetManagement.Application.Features.Dashboard;
using AssetManagement.Application.Features.Onboarding;
using AssetManagement.Application.Features.Reports;
using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Enums;
using AssetManagement.UnitTests.Support;
using Mapster;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.UnitTests.Application;

public class AssetCategoryHandlerTests
{
    private readonly FakeDocumentNumbers _numbers = new();

    private static async Task<AssetManagement.Application.Contracts.AssetCategoryDto> CreateAsync(
        AssetManagement.Infrastructure.Persistence.UnitOfWork uow, string code = "it", string name = "IT Equipment", int? profileId = null)
    {
        var result = await new CreateAssetCategoryCommandHandler(uow)
            .Handle(new CreateAssetCategoryCommand(code, name, null, profileId, "admin"), default);
        result.Succeeded.Should().BeTrue(result.Message);
        return result.Data;
    }

    [Fact]
    public async Task Create_NormalisesCode_AndRejectsDuplicates()
    {
        var (db, uow) = TestDb.CreateUow();
        var handler = new CreateAssetCategoryCommandHandler(uow);

        var created = await handler.Handle(new CreateAssetCategoryCommand(" it ", "IT Equipment", "  desc ", null, "admin"), default);
        var duplicate = await handler.Handle(new CreateAssetCategoryCommand("IT", "Other", null, null, "admin"), default);

        created.Succeeded.Should().BeTrue();
        created.Data.Code.Should().Be("IT");
        created.Data.Description.Should().Be("desc");
        created.Data.Status.Should().Be(StatusCode.Active);
        duplicate.Succeeded.Should().BeFalse();
        (await db.AssetCategories.CountAsync()).Should().Be(1);
    }

    [Theory]
    [InlineData("", "Name")]
    [InlineData("A B", "Name")]
    [InlineData("IT!", "Name")]
    [InlineData("IT", "")]
    public void Validator_RejectsBadInput(string code, string name) =>
        new CreateAssetCategoryCommandValidator().Validate(new CreateAssetCategoryCommand(code, name, null, null, null)).IsValid.Should().BeFalse();

    [Fact]
    public async Task Create_RejectsUnknownOrInactiveProfile()
    {
        var (db, uow) = TestDb.CreateUow();
        db.DepreciationProfiles.Add(new DepreciationProfile { Code = "OLD", Name = "Old", UsefulLifeMonths = 12, Status = StatusCode.Inactive });
        await db.SaveChangesAsync();
        var inactiveId = (await db.DepreciationProfiles.SingleAsync()).Id;
        var handler = new CreateAssetCategoryCommandHandler(uow);

        (await handler.Handle(new CreateAssetCategoryCommand("A", "A", null, 999, null), default)).Succeeded.Should().BeFalse();
        (await handler.Handle(new CreateAssetCategoryCommand("B", "B", null, inactiveId, null), default)).Succeeded.Should().BeFalse();
    }

    [Fact]
    public async Task Update_ChangesNameProfileAndStatus_ButNotCode()
    {
        var (db, uow) = TestDb.CreateUow();
        db.DepreciationProfiles.Add(new DepreciationProfile { Code = "IT3", Name = "IT", UsefulLifeMonths = 36 });
        await db.SaveChangesAsync();
        var profile = await db.DepreciationProfiles.SingleAsync();
        var category = await CreateAsync(uow);

        var result = await new UpdateAssetCategoryCommandHandler(uow)
            .Handle(new UpdateAssetCategoryCommand(category.Id, "Technology", "all IT", profile.Id, false, "editor"), default);
        var missing = await new UpdateAssetCategoryCommandHandler(uow)
            .Handle(new UpdateAssetCategoryCommand(999, "x", null, null, true, "editor"), default);

        result.Succeeded.Should().BeTrue();
        result.Data.Code.Should().Be("IT");
        result.Data.Name.Should().Be("Technology");
        result.Data.DefaultProfileCode.Should().Be("IT3");
        result.Data.Status.Should().Be(StatusCode.Inactive);
        missing.Status.Should().Be(HttpStatus.NotFound);
    }

    [Fact]
    public async Task List_ActiveOnly_AndSyncIncludesDeactivatedChanges()
    {
        var (db, uow) = TestDb.CreateUow();
        var a = await CreateAsync(uow, "A", "Alpha");
        await CreateAsync(uow, "B", "Beta");
        await new UpdateAssetCategoryCommandHandler(uow).Handle(new UpdateAssetCategoryCommand(a.Id, "Alpha", null, null, false, "x"), default);
        var query = new GetAssetCategoriesQueryHandler(uow);

        var active = (await query.Handle(new GetAssetCategoriesQuery(), default)).Data;
        var all = (await query.Handle(new GetAssetCategoriesQuery(ActiveOnly: false), default)).Data;
        var sync = (await query.Handle(new GetAssetCategoriesQuery(true, DateTime.Now.AddMinutes(-5)), default)).Data;
        var none = (await query.Handle(new GetAssetCategoriesQuery(true, DateTime.Now.AddMinutes(5)), default)).Data;

        active.Should().ContainSingle().Which.Code.Should().Be("B");
        all.Should().HaveCount(2);
        sync.Should().HaveCount(2, "a sync must carry deactivated categories so the client can drop them");
        none.Should().BeEmpty();
    }

    [Fact]
    public async Task Assign_SetsAndClearsCategory_AndRejectsInactive()
    {
        var (db, uow) = TestDb.CreateUow();
        var asset = TestDb.NewAsset();
        db.Assets.Add(asset);
        await db.SaveChangesAsync();
        var active = await CreateAsync(uow, "A", "Alpha");
        var inactive = await CreateAsync(uow, "B", "Beta");
        await new UpdateAssetCategoryCommandHandler(uow).Handle(new UpdateAssetCategoryCommand(inactive.Id, "Beta", null, null, false, "x"), default);
        var handler = new AssignAssetCategoryCommandHandler(uow);

        (await handler.Handle(new AssignAssetCategoryCommand(asset.Id, active.Id), default)).Succeeded.Should().BeTrue();
        (await db.Assets.SingleAsync()).CategoryId.Should().Be(active.Id);
        (await new GetAssetCategoriesQueryHandler(uow).Handle(new GetAssetCategoriesQuery(), default)).Data.Single().AssetCount.Should().Be(1);

        (await handler.Handle(new AssignAssetCategoryCommand(asset.Id, inactive.Id), default)).Succeeded.Should().BeFalse();
        (await handler.Handle(new AssignAssetCategoryCommand(asset.Id, 999), default)).Succeeded.Should().BeFalse();
        (await handler.Handle(new AssignAssetCategoryCommand(999, active.Id), default)).Status.Should().Be(HttpStatus.NotFound);

        (await handler.Handle(new AssignAssetCategoryCommand(asset.Id, null), default)).Succeeded.Should().BeTrue();
        (await db.Assets.SingleAsync()).CategoryId.Should().BeNull();
    }

    [Fact]
    public async Task CreateAndUpdateAsset_AcceptOnlyActiveCategories()
    {
        var (db, uow) = TestDb.CreateUow();
        var category = await CreateAsync(uow);
        var create = new CreateAssetCommandHandler(uow, new Mapper(new TypeAdapterConfig()), new SlugGenerator(uow));
        var command = new CreateAssetCommand
        {
            AssetNumber = "A-1", AssetName = "Laptop", Department = "IT", Description = "d", Status = "In Use", Location = "HO", CategoryId = category.Id
        };

        var created = await create.Handle(command, default);
        var unknown = await create.Handle(command with { AssetNumber = "A-2", CategoryId = 999 }, default);

        created.Succeeded.Should().BeTrue();
        created.Data.CategoryId.Should().Be(category.Id);
        unknown.Succeeded.Should().BeFalse();

        var update = new UpdateAssetCommandHandler(uow);
        var clear = await update.Handle(new UpdateAssetCommand
        {
            Id = created.Data.Id, AssetNumber = "A-1", AssetName = "Laptop", Department = "IT", Description = "d", Status = "In Use", Location = "HO", CategoryId = null
        }, default);
        var bad = await update.Handle(new UpdateAssetCommand
        {
            Id = created.Data.Id, AssetNumber = "A-1", AssetName = "Laptop", Department = "IT", Description = "d", Status = "In Use", Location = "HO", CategoryId = 999
        }, default);

        clear.Succeeded.Should().BeTrue();
        (await db.Assets.SingleAsync()).CategoryId.Should().BeNull();
        bad.Succeeded.Should().BeFalse();
    }

    private async Task<PurchaseOrderDto> ApprovedPoAsync(AssetManagement.Infrastructure.Persistence.UnitOfWork uow, string? categoryCode, int? profileId = null)
    {
        var created = await new CreatePurchaseOrderCommandHandler(uow, _numbers).Handle(new CreatePurchaseOrderCommand(
            "Dell", null, null, "USD", null,
            [new PurchaseOrderLineInput { Description = "Latitude", CategoryCode = categoryCode, Quantity = 5, UnitCost = 1000, DepreciationProfileId = profileId }], "buyer"), default);
        created.Succeeded.Should().BeTrue(created.Message);
        await new ApprovePurchaseOrderCommandHandler(uow).Handle(new ApprovePurchaseOrderCommand(created.Data.Id, "boss"), default);
        return created.Data;
    }

    [Fact]
    public async Task Po_RejectsUnknownOrInactiveCategory_AndStoresUpperCaseCode()
    {
        var (_, uow) = TestDb.CreateUow();
        var category = await CreateAsync(uow, "IT", "IT Equipment");
        var create = new CreatePurchaseOrderCommandHandler(uow, _numbers);
        PurchaseOrderLineInput Line(string? code) => new() { Description = "x", CategoryCode = code, Quantity = 1, UnitCost = 1 };

        var ok = await create.Handle(new CreatePurchaseOrderCommand("V", null, null, "USD", null, [Line("it")], "u"), default);
        var none = await create.Handle(new CreatePurchaseOrderCommand("V", null, null, "USD", null, [Line(null)], "u"), default);
        var unknown = await create.Handle(new CreatePurchaseOrderCommand("V", null, null, "USD", null, [Line("NOPE")], "u"), default);
        await new UpdateAssetCategoryCommandHandler(uow).Handle(new UpdateAssetCategoryCommand(category.Id, "IT", null, null, false, "x"), default);
        var inactive = await create.Handle(new CreatePurchaseOrderCommand("V", null, null, "USD", null, [Line("IT")], "u"), default);

        ok.Data.Lines.Single().CategoryCode.Should().Be("IT");
        none.Succeeded.Should().BeTrue();
        unknown.Succeeded.Should().BeFalse();
        inactive.Succeeded.Should().BeFalse();
    }

    [Fact]
    public async Task Tag_SetsCategory_AndFallsBackToCategoryProfile()
    {
        var (db, uow) = TestDb.CreateUow();
        db.DepreciationProfiles.AddRange(
            new DepreciationProfile { Code = "CAT36", Name = "Category default", UsefulLifeMonths = 36 },
            new DepreciationProfile { Code = "LINE24", Name = "Line profile", UsefulLifeMonths = 24 });
        await db.SaveChangesAsync();
        var catProfile = await db.DepreciationProfiles.SingleAsync(p => p.Code == "CAT36");
        var lineProfile = await db.DepreciationProfiles.SingleAsync(p => p.Code == "LINE24");
        var category = await CreateAsync(uow, "IT", "IT", catProfile.Id);

        async Task<Asset> TagFirstAsync(PurchaseOrderDto po, string number)
        {
            var grn = await new CreateGoodsReceiptCommandHandler(uow, _numbers).Handle(
                new CreateGoodsReceiptCommand(po.Id, null, "keeper", null,
                    [new GoodsReceiptLineInput { PurchaseOrderLineId = po.Lines[0].Id, QuantityReceived = 1 }], "keeper"), default);
            var result = await new TagAssetsFromGoodsReceiptCommandHandler(uow, new SlugGenerator(uow), new Mapper(new TypeAdapterConfig()))
                .Handle(new TagAssetsFromGoodsReceiptCommand(grn.Data.Lines[0].Id,
                    [new TagAssetInput { AssetNumber = number, Department = "IT", Location = "HQ" }], null, null), default);
            result.Succeeded.Should().BeTrue(result.Message);
            return await db.Assets.SingleAsync(a => a.AssetNumber == number);
        }

        var viaCategory = await TagFirstAsync(await ApprovedPoAsync(uow, "IT"), "CAT-1");
        var viaLine = await TagFirstAsync(await ApprovedPoAsync(uow, "IT", lineProfile.Id), "CAT-2");
        var uncategorised = await TagFirstAsync(await ApprovedPoAsync(uow, null), "CAT-3");

        viaCategory.CategoryId.Should().Be(category.Id);
        viaCategory.DepreciationProfileId.Should().Be(catProfile.Id);
        viaCategory.UsefulLifeMonths.Should().Be(36);
        viaLine.DepreciationProfileId.Should().Be(lineProfile.Id, "the PO line profile wins over the category default");
        uncategorised.CategoryId.Should().BeNull();
        uncategorised.DepreciationProfileId.Should().BeNull();
    }

    [Fact]
    public async Task Dashboard_AndRegisterReport_UseCategories()
    {
        var (db, uow) = TestDb.CreateUow();
        var it = await CreateAsync(uow, "IT", "IT Equipment");
        var furn = await CreateAsync(uow, "FURN", "Furniture");
        var a1 = TestDb.NewAsset(); a1.AssetNumber = "R-1"; a1.CategoryId = it.Id;
        var a2 = TestDb.NewAsset(); a2.AssetNumber = "R-2"; a2.CategoryId = it.Id;
        var a3 = TestDb.NewAsset(); a3.AssetNumber = "R-3"; a3.CategoryId = furn.Id;
        var a4 = TestDb.NewAsset(); a4.AssetNumber = "R-4";
        db.Assets.AddRange(a1, a2, a3, a4);
        await db.SaveChangesAsync();

        var dashboard = (await new GetDashboardQueryHandler(uow).Handle(new GetDashboardQuery(), default)).Data;
        var register = (await new GetReportQueryHandler(uow).Handle(
            new GetReportQuery(ReportCatalog.AssetRegister, new ReportFilter(CategoryId: it.Id)), default)).Data;

        dashboard.ByCategory.Select(c => (c.Label, c.Count)).Should().BeEquivalentTo(
            [("IT Equipment", 2), ("Furniture", 1), ("Uncategorised", 1)]);
        register.Tables.Single().Rows.Should().HaveCount(2);
        register.Tables.Single().Rows.Should().OnlyContain(r => (string?)r[5] == "IT Equipment");
        register.Parameters.Should().Contain(p => p.Key == "Category" && p.Value == "IT Equipment");
    }

    [Fact]
    public async Task AssetsList_CanFilterByCategory()
    {
        var (db, uow) = TestDb.CreateUow();
        var it = await CreateAsync(uow);
        var a1 = TestDb.NewAsset(); a1.AssetNumber = "L-1"; a1.CategoryId = it.Id;
        var a2 = TestDb.NewAsset(); a2.AssetNumber = "L-2";
        db.Assets.AddRange(a1, a2);
        await db.SaveChangesAsync();

        var byCategory = await uow.Assets.GetPagedAsync("Category", it.Id.ToString(), 1, 10, null, default);
        var badTerm = await uow.Assets.GetPagedAsync("Category", "abc", 1, 10, null, default);

        byCategory.Items.Should().ContainSingle().Which.AssetNumber.Should().Be("L-1");
        badTerm.Items.Should().BeEmpty();
    }
}
