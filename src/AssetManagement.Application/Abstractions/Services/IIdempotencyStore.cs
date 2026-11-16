namespace AssetManagement.Application.Abstractions.Services;

public enum IdempotencyOutcome
{
    /// <summary>First time this key is seen: run the request, then call Complete or Abandon.</summary>
    Started,

    /// <summary>The same request already succeeded: return the stored response.</summary>
    Replay,

    /// <summary>The key was used before for a different request.</summary>
    Mismatch,

    /// <summary>The first request with this key is still running.</summary>
    InProgress
}

public sealed record StoredResponse(int Status, string? ContentType, string? Body);

public sealed record IdempotencyDecision(IdempotencyOutcome Outcome, StoredResponse? Response = null);

/// <summary>
/// Remembers successful responses per (key, actor) so a request retried by an offline client is not applied twice.
/// Every call commits on its own, independent of the request's unit of work.
/// </summary>
public interface IIdempotencyStore
{
    Task<IdempotencyDecision> BeginAsync(string key, string actor, string method, string path, string requestHash, CancellationToken ct);

    Task CompleteAsync(string key, string actor, StoredResponse response, CancellationToken ct);

    /// <summary>Forgets a key whose request failed or was not successful, so the client can retry it.</summary>
    Task AbandonAsync(string key, string actor, CancellationToken ct);

    Task<int> PurgeAsync(DateTime olderThan, CancellationToken ct);
}
