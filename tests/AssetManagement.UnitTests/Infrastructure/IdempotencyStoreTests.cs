using AssetManagement.Application.Abstractions.Services;
using AssetManagement.Infrastructure.Idempotency;
using AssetManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AssetManagement.UnitTests.Infrastructure;

public class IdempotencyStoreTests
{
    private static (IdempotencyStore Store, ServiceProvider Provider) Create(IdempotencyOptions? options = null)
    {
        var dbName = Guid.NewGuid().ToString();
        var services = new ServiceCollection();
        services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(dbName).ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
        var provider = services.BuildServiceProvider();

        using (var scope = provider.CreateScope())
            scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();

        return (new IdempotencyStore(provider.GetRequiredService<IServiceScopeFactory>(), Options.Create(options ?? new IdempotencyOptions())), provider);
    }

    private static Task<IdempotencyDecision> Begin(IdempotencyStore store, string key = "key-00000001", string actor = "a@lolc.com", string hash = "H1") =>
        store.BeginAsync(key, actor, "POST", "/api/Asset", hash, default);

    [Fact]
    public async Task FirstRequest_Starts_ThenSameRequestReplaysTheStoredResponse()
    {
        var (store, _) = Create();

        (await Begin(store)).Outcome.Should().Be(IdempotencyOutcome.Started);
        await store.CompleteAsync("key-00000001", "a@lolc.com", new StoredResponse(200, "application/json", "{\"ok\":true}"), default);
        var again = await Begin(store);

        again.Outcome.Should().Be(IdempotencyOutcome.Replay);
        again.Response.Should().Be(new StoredResponse(200, "application/json", "{\"ok\":true}"));
    }

    [Fact]
    public async Task SameKeyWithDifferentRequest_IsMismatch()
    {
        var (store, _) = Create();
        await Begin(store);

        (await Begin(store, hash: "OTHER")).Outcome.Should().Be(IdempotencyOutcome.Mismatch);
    }

    [Fact]
    public async Task SecondRequestWhileFirstIsRunning_IsInProgress()
    {
        var (store, _) = Create();
        await Begin(store);

        (await Begin(store)).Outcome.Should().Be(IdempotencyOutcome.InProgress);
    }

    [Fact]
    public async Task Abandon_AllowsTheKeyToBeUsedAgain()
    {
        var (store, _) = Create();
        await Begin(store);

        await store.AbandonAsync("key-00000001", "a@lolc.com", default);

        (await Begin(store)).Outcome.Should().Be(IdempotencyOutcome.Started);
    }

    [Fact]
    public async Task Abandon_NeverDeletesACompletedRecord()
    {
        var (store, _) = Create();
        await Begin(store);
        await store.CompleteAsync("key-00000001", "a@lolc.com", new StoredResponse(200, null, "x"), default);

        await store.AbandonAsync("key-00000001", "a@lolc.com", default);

        (await Begin(store)).Outcome.Should().Be(IdempotencyOutcome.Replay);
    }

    [Fact]
    public async Task KeysAreScopedPerActor()
    {
        var (store, _) = Create();
        await Begin(store, actor: "a@lolc.com");
        await store.CompleteAsync("key-00000001", "a@lolc.com", new StoredResponse(200, null, "A"), default);

        (await Begin(store, actor: "b@lolc.com")).Outcome.Should().Be(IdempotencyOutcome.Started);
    }

    [Fact]
    public async Task CrashedPendingAttempt_CanBeTakenOverAfterTheTimeout()
    {
        var (store, provider) = Create(new IdempotencyOptions { PendingTimeout = TimeSpan.FromMinutes(5) });
        await Begin(store);

        using (var scope = provider.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            (await db.IdempotencyRecords.SingleAsync()).CreatedAt = DateTime.Now.AddMinutes(-10);
            await db.SaveChangesAsync();
        }

        (await Begin(store)).Outcome.Should().Be(IdempotencyOutcome.Started);
        (await Begin(store)).Outcome.Should().Be(IdempotencyOutcome.InProgress, "the takeover restarts the clock");
    }

    [Fact]
    public async Task Purge_RemovesOnlyOldRecords()
    {
        var (store, provider) = Create();
        await Begin(store, key: "old-00000001");
        await Begin(store, key: "new-00000001");

        using (var scope = provider.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            (await db.IdempotencyRecords.SingleAsync(r => r.Key == "old-00000001")).CreatedAt = DateTime.Now.AddDays(-8);
            await db.SaveChangesAsync();
        }

        var removed = await store.PurgeAsync(DateTime.Now.AddDays(-7), default);

        removed.Should().Be(1);
        using var check = provider.CreateScope();
        (await check.ServiceProvider.GetRequiredService<AppDbContext>().IdempotencyRecords.SingleAsync()).Key.Should().Be("new-00000001");
    }
}
