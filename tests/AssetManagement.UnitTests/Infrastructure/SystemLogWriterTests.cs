using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Domain.Entities;
using AssetManagement.Infrastructure.Logging;
using AssetManagement.Infrastructure.Options;
using AssetManagement.UnitTests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace AssetManagement.UnitTests.Infrastructure;

public class SystemLogWriterTests
{
    private static SystemLogWriter CreateWriter(AssetManagement.Infrastructure.Persistence.AppDbContext db, SystemLogOptions options)
    {
        var env = Substitute.For<IHostEnvironment>();
        env.ContentRootPath.Returns(Path.GetTempPath());
        return new SystemLogWriter(db, env, Options.Create(options), NullLogger<SystemLogWriter>.Instance);
    }

    [Fact]
    public async Task LogAsync_WritesRowToDatabase_AndTruncatesLongValues()
    {
        var db = TestDb.CreateContext();
        var writer = CreateWriter(db, new SystemLogOptions { WriteToFile = false });

        await writer.LogAsync(new SystemLog
        {
            Module = "Supplier",
            Action = "Create",
            Method = "POST",
            Url = "/Supplier/Create",
            Description = new string('x', 900),
            CreatedBy = "sam@lolc.com",
            ResponseStatus = 302
        });

        var stored = await db.SystemLogs.SingleAsync();
        stored.Module.Should().Be("Supplier");
        stored.CreatedBy.Should().Be("sam@lolc.com");
        stored.Description!.Length.Should().Be(500);
    }

    [Fact]
    public async Task LogAsync_SkipsDatabase_WhenDisabled()
    {
        var db = TestDb.CreateContext();
        var writer = CreateWriter(db, new SystemLogOptions { WriteToFile = false, WriteToDatabase = false });

        await writer.LogAsync(new SystemLog { Module = "Asset" });

        (await db.SystemLogs.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task AuditQuery_FiltersByUserModuleAndFailures()
    {
        var (db, uow) = TestDb.CreateUow();
        db.SystemLogs.AddRange(
            new SystemLog { Module = "Asset", CreatedBy = "a@lolc.com", Url = "/Assets/Edit/1", Method = "POST", ResponseStatus = 302, CreatedOn = new DateTime(2026, 10, 1, 9, 0, 0) },
            new SystemLog { Module = "Supplier", CreatedBy = "b@lolc.com", Url = "/Supplier/Create", Method = "POST", ResponseStatus = 500, CreatedOn = new DateTime(2026, 10, 2, 9, 0, 0) },
            new SystemLog { Module = "Supplier", CreatedBy = "b@lolc.com", Url = "/Supplier/Edit", Method = "POST", ResponseStatus = 302, CreatedOn = new DateTime(2026, 10, 3, 9, 0, 0) });
        await db.SaveChangesAsync();

        var bySupplier = await uow.SystemLogs.GetPagedAsync(new AuditLogFilter(null, null, null, "Supplier", null, null, false), 1, 10, default);
        var failed = await uow.SystemLogs.GetPagedAsync(new AuditLogFilter(null, null, "b@", null, null, null, true), 1, 10, default);
        var dated = await uow.SystemLogs.GetPagedAsync(new AuditLogFilter(new DateTime(2026, 10, 2), new DateTime(2026, 10, 2), null, null, null, null, false), 1, 10, default);

        bySupplier.Total.Should().Be(2);
        bySupplier.Items.First().Url.Should().Be("/Supplier/Edit", "newest first");
        failed.Items.Should().ContainSingle().Which.ResponseStatus.Should().Be(500);
        dated.Items.Should().ContainSingle().Which.Url.Should().Be("/Supplier/Create");
        (await uow.SystemLogs.GetModulesAsync(default)).Should().Equal("Asset", "Supplier");
    }
}
