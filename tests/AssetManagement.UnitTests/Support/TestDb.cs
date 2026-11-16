using AssetManagement.Domain.Entities;
using AssetManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AssetManagement.UnitTests.Support;

public static class TestDb
{
    public static AppDbContext CreateContext(string? name = null)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(name ?? Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }

    public static (AppDbContext Db, UnitOfWork Uow) CreateUow()
    {
        var db = CreateContext();
        return (db, new UnitOfWork(db));
    }

    public static Asset NewAsset(string status = "In Use", decimal cost = 1000, DateTime? purchaseDate = null) => new()
    {
        AssetNumber = "A-001",
        AssetName = "Laptop",
        Department = "IT",
        Description = "Test asset",
        Status = status,
        Location = "Head Office",
        PurchaseCost = cost,
        PurchaseDate = purchaseDate ?? DateTime.Now.AddYears(-1),
        Slug = Guid.NewGuid().ToString("N")[..9]
    };
}
