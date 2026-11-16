using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssetManagement.Domain.Entities;

[Table("API_IDEMPOTENCY")]
public class IdempotencyRecord
{
    [Column("IDEMPOTENCY_KEY")]
    [StringLength(64)]
    public string Key { get; set; } = string.Empty;

    [Column("ACTOR")]
    [StringLength(200)]
    public string Actor { get; set; } = string.Empty;

    [Column("METHOD")]
    [StringLength(10)]
    public string Method { get; set; } = string.Empty;

    [Column("PATH")]
    [StringLength(500)]
    public string Path { get; set; } = string.Empty;

    [Column("REQUEST_HASH")]
    [StringLength(64)]
    public string RequestHash { get; set; } = string.Empty;

    /// <summary>Pending while the first request runs, Completed once its successful response is stored.</summary>
    [Column("STATE")]
    [StringLength(20)]
    public string State { get; set; } = IdempotencyState.Pending;

    [Column("RESPONSE_STATUS")]
    public int? ResponseStatus { get; set; }

    [Column("RESPONSE_CONTENT_TYPE")]
    [StringLength(100)]
    public string? ResponseContentType { get; set; }

    [Column("RESPONSE_BODY", TypeName = "NCLOB")]
    public string? ResponseBody { get; set; }

    [Column("CREATED_AT")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [Column("COMPLETED_AT")]
    public DateTime? CompletedAt { get; set; }
}

public static class IdempotencyState
{
    public const string Pending = "Pending";
    public const string Completed = "Completed";
}
