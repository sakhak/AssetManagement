namespace AssetManagement.Infrastructure.Idempotency;

public sealed class IdempotencyOptions
{
    public const string SectionName = "Idempotency";

    /// <summary>How long a stored response can be replayed. Offline clients may retry for days.</summary>
    public TimeSpan Retention { get; set; } = TimeSpan.FromDays(7);

    /// <summary>A pending record older than this is treated as a crashed attempt and may be taken over.</summary>
    public TimeSpan PendingTimeout { get; set; } = TimeSpan.FromMinutes(5);

    public TimeSpan CleanupInterval { get; set; } = TimeSpan.FromHours(6);
}
