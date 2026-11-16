using AssetManagement.Application.Common;
using AssetManagement.Application.Common.Models;
using AssetManagement.Application.Contracts.Onboarding;
using AssetManagement.Application.Features.Onboarding;
using AssetManagement.Domain.Constants;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Enums;
using AssetManagement.Infrastructure.Persistence;
using AssetManagement.UnitTests.Support;
using Mapster;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.UnitTests.Application;

public class OnboardingHandlerTests
{
    private readonly FakeDocumentNumbers _numbers = new();

    private static List<PurchaseOrderLineInput> Lines(int quantity = 10, decimal unitCost = 1200, int? profileId = null) =>
    [
        new() { Description = "Dell Latitude 5420", CategoryCode = "IT", Quantity = quantity, UnitCost = unitCost, DepreciationProfileId = profileId }
    ];

    private async Task<PurchaseOrderDto> CreatePoAsync(UnitOfWork uow, List<PurchaseOrderLineInput>? lines = null, bool approve = true)
    {
        if (await uow.AssetCategories.FindByCodeAsync("IT", default) is null)
        {
            uow.AssetCategories.Add(new AssetCategory { Code = "IT", Name = "IT Equipment" });
            await uow.SaveChangesAsync();
        }

        var created = await new CreatePurchaseOrderCommandHandler(uow, _numbers).Handle(
            new CreatePurchaseOrderCommand("Dell Technologies", null, null, "USD", null, lines ?? Lines(), "buyer"), default);
        created.Succeeded.Should().BeTrue(created.Message);

        if (approve)
            (await new ApprovePurchaseOrderCommandHandler(uow).Handle(new ApprovePurchaseOrderCommand(created.Data.Id, "boss"), default))
                .Succeeded.Should().BeTrue();

        return created.Data;
    }

    private async Task<Result<GoodsReceiptDto>> ReceiveAsync(UnitOfWork uow, PurchaseOrderDto po, int quantity) =>
        await new CreateGoodsReceiptCommandHandler(uow, _numbers).Handle(
            new CreateGoodsReceiptCommand(po.Id, null, "storekeeper", null,
                [new GoodsReceiptLineInput { PurchaseOrderLineId = po.Lines[0].Id, QuantityReceived = quantity }], "storekeeper"), default);

    private static TagAssetInput Tag(string number) => new() { AssetNumber = number, Department = "IT", Location = "Phnom Penh HQ" };

    private static Task<Result<List<AssetManagement.Application.Contracts.Responses.AssetResponse>>> TagAsync(
        UnitOfWork uow, int lineId, int? profileId = null, params string[] numbers) =>
        new TagAssetsFromGoodsReceiptCommandHandler(uow, new SlugGenerator(uow), new Mapper(new TypeAdapterConfig()))
            .Handle(new TagAssetsFromGoodsReceiptCommand(lineId, numbers.Select(Tag).ToList(), profileId, null), default);

    [Fact]
    public async Task CreatePo_StartsAsDraft_WithNumberAndTotals()
    {
        var (_, uow) = TestDb.CreateUow();

        var po = await CreatePoAsync(uow, approve: false);

        po.Status.Should().Be(PurchaseOrderStatus.Draft);
        po.PoNumber.Should().Be("PO_1");
        po.TotalAmount.Should().Be(12000m);
        po.Lines.Should().ContainSingle().Which.LineNo.Should().Be(1);
    }

    [Fact]
    public async Task CreatePo_WithUnknownProfile_Fails()
    {
        var (_, uow) = TestDb.CreateUow();

        var result = await new CreatePurchaseOrderCommandHandler(uow, _numbers).Handle(
            new CreatePurchaseOrderCommand("V", null, null, null, null, Lines(profileId: 99), null), default);

        result.Succeeded.Should().BeFalse();
    }

    [Fact]
    public async Task UpdatePo_ReplacesLines_OnlyWhileDraft()
    {
        var (db, uow) = TestDb.CreateUow();
        var po = await CreatePoAsync(uow, approve: false);
        var update = new UpdatePurchaseOrderCommand(po.Id, "Dell", null, null, "USD", "changed",
            [new() { Description = "Mouse", Quantity = 5, UnitCost = 10 }, new() { Description = "Keyboard", Quantity = 5, UnitCost = 20 }], "buyer");

        var draft = await new UpdatePurchaseOrderCommandHandler(uow).Handle(update, default);
        await new ApprovePurchaseOrderCommandHandler(uow).Handle(new ApprovePurchaseOrderCommand(po.Id, "boss"), default);
        var approved = await new UpdatePurchaseOrderCommandHandler(uow).Handle(update, default);

        draft.Data.Lines.Should().HaveCount(2);
        draft.Data.TotalAmount.Should().Be(150m);
        (await db.PurchaseOrderLines.CountAsync()).Should().Be(2);
        approved.Succeeded.Should().BeFalse();
    }

    [Fact]
    public async Task ApprovePo_OnlyFromDraft()
    {
        var (_, uow) = TestDb.CreateUow();
        var po = await CreatePoAsync(uow);

        var again = await new ApprovePurchaseOrderCommandHandler(uow).Handle(new ApprovePurchaseOrderCommand(po.Id, "boss"), default);

        again.Succeeded.Should().BeFalse();
    }

    [Fact]
    public async Task CancelPo_BlockedOnceGoodsWereReceived()
    {
        var (_, uow) = TestDb.CreateUow();
        var cancellable = await CreatePoAsync(uow);
        var received = await CreatePoAsync(uow);
        await ReceiveAsync(uow, received, 1);

        var ok = await new CancelPurchaseOrderCommandHandler(uow).Handle(new CancelPurchaseOrderCommand(cancellable.Id, "u"), default);
        var blocked = await new CancelPurchaseOrderCommandHandler(uow).Handle(new CancelPurchaseOrderCommand(received.Id, "u"), default);

        ok.Data.Status.Should().Be(PurchaseOrderStatus.Cancelled);
        blocked.Succeeded.Should().BeFalse();
    }

    [Fact]
    public async Task Grn_AgainstDraftPo_Fails()
    {
        var (_, uow) = TestDb.CreateUow();
        var po = await CreatePoAsync(uow, approve: false);

        var result = await ReceiveAsync(uow, po, 1);

        result.Succeeded.Should().BeFalse();
    }

    [Fact]
    public async Task Grn_PartialThenComplete_MovesPoStatus()
    {
        var (db, uow) = TestDb.CreateUow();
        var po = await CreatePoAsync(uow);

        var first = await ReceiveAsync(uow, po, 4);
        var afterFirst = (await new GetPurchaseOrderByIdQueryHandler(uow).Handle(new GetPurchaseOrderByIdQuery(po.Id), default)).Data;
        var second = await ReceiveAsync(uow, po, 6);
        var afterSecond = (await new GetPurchaseOrderByIdQueryHandler(uow).Handle(new GetPurchaseOrderByIdQuery(po.Id), default)).Data;

        first.Data.GrnNumber.Should().Be("GRN_1");
        afterFirst.Status.Should().Be(PurchaseOrderStatus.PartiallyReceived);
        afterFirst.Lines[0].ReceivedQuantity.Should().Be(4);
        second.Succeeded.Should().BeTrue();
        afterSecond.Status.Should().Be(PurchaseOrderStatus.Received);
        (await db.GoodsReceipts.CountAsync()).Should().Be(2);
    }

    [Fact]
    public async Task Grn_CannotReceiveMoreThanOrdered()
    {
        var (db, uow) = TestDb.CreateUow();
        var po = await CreatePoAsync(uow);
        await ReceiveAsync(uow, po, 8);

        var result = await ReceiveAsync(uow, po, 3);

        result.Succeeded.Should().BeFalse();
        result.Message.Should().Contain("only 2 unit(s) remaining");
        (await db.GoodsReceipts.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Grn_LineFromAnotherPo_Fails()
    {
        var (_, uow) = TestDb.CreateUow();
        var first = await CreatePoAsync(uow);
        var second = await CreatePoAsync(uow);

        var result = await new CreateGoodsReceiptCommandHandler(uow, _numbers).Handle(
            new CreateGoodsReceiptCommand(first.Id, null, null, null,
                [new GoodsReceiptLineInput { PurchaseOrderLineId = second.Lines[0].Id, QuantityReceived = 1 }], null), default);

        result.Succeeded.Should().BeFalse();
    }

    [Fact]
    public async Task Tag_CreatesAssets_WithCostCurrencyLinkAndProfileSnapshot()
    {
        var (db, uow) = TestDb.CreateUow();
        var profile = new DepreciationProfile { Code = "IT", Name = "IT", UsefulLifeMonths = 36 };
        db.DepreciationProfiles.Add(profile);
        await db.SaveChangesAsync();
        var po = await CreatePoAsync(uow, Lines(profileId: profile.Id));
        var grn = (await ReceiveAsync(uow, po, 3)).Data;

        var result = await TagAsync(uow, grn.Lines[0].Id, null, "ASSET-001", "ASSET-002");

        result.Succeeded.Should().BeTrue(result.Message);
        var assets = await db.Assets.OrderBy(a => a.AssetNumber).ToListAsync();
        assets.Should().HaveCount(2);
        assets[0].PurchaseCost.Should().Be(1200m);
        assets[0].Currency.Should().Be("USD");
        assets[0].AssetName.Should().Be("Dell Latitude 5420");
        assets[0].Status.Should().Be(AssetStatus.Available);
        assets[0].GoodsReceiptLineId.Should().Be(grn.Lines[0].Id);
        assets[0].UsefulLifeMonths.Should().Be(36);
        assets[0].DepreciationStartDate.Should().Be(grn.ReceivedDate);
        assets[0].Slug.Should().HaveLength(9);

        var after = (await new GetGoodsReceiptByIdQueryHandler(uow).Handle(new GetGoodsReceiptByIdQuery(grn.Id), default)).Data;
        after.Lines[0].TaggedQuantity.Should().Be(2);
        after.Lines[0].RemainingToTag.Should().Be(1);
    }

    [Fact]
    public async Task Tag_MoreThanReceived_Fails()
    {
        var (db, uow) = TestDb.CreateUow();
        var po = await CreatePoAsync(uow);
        var grn = (await ReceiveAsync(uow, po, 1)).Data;

        var result = await TagAsync(uow, grn.Lines[0].Id, null, "A-1", "A-2");

        result.Succeeded.Should().BeFalse();
        (await db.Assets.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Tag_AssetNumberAlreadyUsed_Fails()
    {
        var (db, uow) = TestDb.CreateUow();
        var existing = TestDb.NewAsset();
        existing.AssetNumber = "TAKEN-1";
        db.Assets.Add(existing);
        await db.SaveChangesAsync();
        var po = await CreatePoAsync(uow);
        var grn = (await ReceiveAsync(uow, po, 2)).Data;

        var result = await TagAsync(uow, grn.Lines[0].Id, null, "TAKEN-1");

        result.Succeeded.Should().BeFalse();
        result.Message.Should().Contain("TAKEN-1");
    }

    [Fact]
    public async Task Tag_UnknownLine_ReturnsNotFound()
    {
        var (_, uow) = TestDb.CreateUow();

        var result = await TagAsync(uow, 999, null, "A-1");

        result.Status.Should().Be(HttpStatus.NotFound);
    }
}
