using AssetManagement.Application.Common;
using AssetManagement.Application.Features.Assets;
using AssetManagement.Domain.Enums;
using AssetManagement.UnitTests.Support;
using Mapster;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.UnitTests.Application;

public class AssetHandlerTests
{
    private static IMapper Mapper() => new Mapper(new TypeAdapterConfig());

    private static CreateAssetCommand NewCommand() => new()
    {
        AssetNumber = "A-1",
        AssetName = "Laptop",
        Department = "IT",
        Description = "desc",
        Status = "In Use",
        Location = "HO",
        PurchaseCost = 500
    };

    [Fact]
    public async Task Create_GeneratesSlug_AndPersists()
    {
        var (db, uow) = TestDb.CreateUow();
        var handler = new CreateAssetCommandHandler(uow, Mapper(), new SlugGenerator(uow));

        var result = await handler.Handle(NewCommand(), default);

        result.Succeeded.Should().BeTrue();
        result.Data.Slug.Should().HaveLength(9);
        (await db.Assets.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Create_WithImage_StoresFileAndLinksAsset()
    {
        var (db, uow) = TestDb.CreateUow();
        var handler = new CreateAssetCommandHandler(uow, Mapper(), new SlugGenerator(uow));

        var command = NewCommand() with { ImageData = [1, 2, 3], ImageFileName = "a.png", ImageContentType = "image/png" };
        var result = await handler.Handle(command, default);

        result.Data.AssetImageId.Should().NotBeNull();
        (await db.FileStorages.SingleAsync()).FileName.Should().Be("a.png");
    }

    [Fact]
    public async Task Update_ChangesOnlyMappedFields()
    {
        var (db, uow) = TestDb.CreateUow();
        var asset = TestDb.NewAsset();
        asset.Currency = "KHR";
        db.Assets.Add(asset);
        await db.SaveChangesAsync();

        var command = new UpdateAssetCommand
        {
            Id = asset.Id, AssetNumber = "B-2", AssetName = "Desk", Department = "Ops", Description = "d",
            PurchaseDate = asset.PurchaseDate, PurchaseCost = 10, Status = "Available", Location = "Branch"
        };
        var result = await new UpdateAssetCommandHandler(uow).Handle(command, default);

        result.Succeeded.Should().BeTrue();
        var stored = await db.Assets.SingleAsync();
        stored.AssetName.Should().Be("Desk");
        stored.Currency.Should().Be("KHR");
    }

    [Fact]
    public async Task Update_UnknownId_StillSucceeds()
    {
        var (_, uow) = TestDb.CreateUow();

        var result = await new UpdateAssetCommandHandler(uow).Handle(new UpdateAssetCommand { Id = 99 }, default);

        result.Succeeded.Should().BeTrue();
    }

    [Fact]
    public async Task Delete_SoftDeletes_AndHidesFromQueries()
    {
        var (db, uow) = TestDb.CreateUow();
        var asset = TestDb.NewAsset();
        db.Assets.Add(asset);
        await db.SaveChangesAsync();

        var deleted = await new DeleteAssetCommandHandler(uow).Handle(new DeleteAssetCommand(asset.Id), default);
        var found = await new GetAssetByIdQueryHandler(uow).Handle(new GetAssetByIdQuery(asset.Id), default);
        var again = await new DeleteAssetCommandHandler(uow).Handle(new DeleteAssetCommand(asset.Id), default);

        deleted.Succeeded.Should().BeTrue();
        found.Status.Should().Be(HttpStatus.NotFound);
        again.Succeeded.Should().BeFalse();
        (await db.Assets.SingleAsync()).Deleted.Should().Be(1);
    }

    [Fact]
    public async Task Paged_FiltersBySearchColumn()
    {
        var (db, uow) = TestDb.CreateUow();
        var a = TestDb.NewAsset(); a.AssetName = "Laptop";
        var b = TestDb.NewAsset(); b.AssetName = "Printer";
        db.Assets.AddRange(a, b);
        await db.SaveChangesAsync();

        var result = await new GetAssetsPagedQueryHandler(uow)
            .Handle(new GetAssetsPagedQuery("AssetName", "print", 1, 10), default);

        result.TotalCount.Should().Be(1);
        result.Data!.Single().AssetName.Should().Be("Printer");
    }
}
