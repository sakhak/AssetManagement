using AssetManagement.Application.Abstractions.Services;
using AssetManagement.Domain.Entities;
using AssetManagement.Infrastructure.Options;
using AssetManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AssetManagement.Infrastructure.Idempotency;

public sealed class IdempotencyStore(IServiceScopeFactory scopeFactory, IOptions<IdempotencyOptions> options) : IIdempotencyStore
{
    public async Task<IdempotencyDecision> BeginAsync(
        string key, string actor, string method, string path, string requestHash, CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var record = new IdempotencyRecord { Key = key, Actor = actor, Method = method, Path = path, RequestHash = requestHash };
        db.IdempotencyRecords.Add(record);

        try
        {
            await db.SaveChangesAsync(ct);
            return new IdempotencyDecision(IdempotencyOutcome.Started);
        }
        catch (Exception)
        {
            // Most likely the key already exists (primary key); anything else is a real failure.
            if (!await ExistsAsync(scopeFactory, key, actor, ct)) throw;
        }

        await using var readScope = scopeFactory.CreateAsyncScope();
        var readDb = readScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var existing = await readDb.IdempotencyRecords.AsNoTracking().FirstAsync(r => r.Key == key && r.Actor == actor, ct);

        if (existing.RequestHash != requestHash)
            return new IdempotencyDecision(IdempotencyOutcome.Mismatch);

        if (existing.State == IdempotencyState.Completed)
            return new IdempotencyDecision(
                IdempotencyOutcome.Replay,
                new StoredResponse(existing.ResponseStatus ?? 200, existing.ResponseContentType, existing.ResponseBody));

        // Still pending: a crashed first attempt must not block the key forever.
        if (existing.CreatedAt < DateTime.Now - options.Value.PendingTimeout)
        {
            var stale = await readDb.IdempotencyRecords.FirstOrDefaultAsync(r => r.Key == key && r.Actor == actor, ct);
            if (stale is { State: IdempotencyState.Pending } && stale.CreatedAt == existing.CreatedAt)
            {
                stale.CreatedAt = DateTime.Now;
                await readDb.SaveChangesAsync(ct);
                return new IdempotencyDecision(IdempotencyOutcome.Started);
            }
        }

        return new IdempotencyDecision(IdempotencyOutcome.InProgress);
    }

    public async Task CompleteAsync(string key, string actor, StoredResponse response, CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var record = await db.IdempotencyRecords.FirstOrDefaultAsync(r => r.Key == key && r.Actor == actor, ct);
        if (record is null) return;

        record.State = IdempotencyState.Completed;
        record.ResponseStatus = response.Status;
        record.ResponseContentType = response.ContentType;
        record.ResponseBody = response.Body;
        record.CompletedAt = DateTime.Now;
        await db.SaveChangesAsync(ct);
    }

    public async Task AbandonAsync(string key, string actor, CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var record = await db.IdempotencyRecords
            .FirstOrDefaultAsync(r => r.Key == key && r.Actor == actor && r.State == IdempotencyState.Pending, ct);
        if (record is null) return;

        db.IdempotencyRecords.Remove(record);
        await db.SaveChangesAsync(ct);
    }

    public async Task<int> PurgeAsync(DateTime olderThan, CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var old = await db.IdempotencyRecords.Where(r => r.CreatedAt < olderThan).ToListAsync(ct);
        db.IdempotencyRecords.RemoveRange(old);
        await db.SaveChangesAsync(ct);
        return old.Count;
    }

    private static async Task<bool> ExistsAsync(IServiceScopeFactory scopeFactory, string key, string actor, CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.IdempotencyRecords.CountAsync(r => r.Key == key && r.Actor == actor, ct) > 0;
    }
}
