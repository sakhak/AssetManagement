using AssetManagement.Application.Abstractions.Services;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Persistence;

public sealed class OracleDocumentNumberGenerator(AppDbContext db)
    : IDocumentNumberGenerator
{
    public async Task<string> NextPurchaseOrderNumberAsync(
        CancellationToken ct) =>
        Format("PO", await NextValueAsync("PO_SEQ", ct));

    public async Task<string> NextGoodsReceiptNumberAsync(
        CancellationToken ct) =>
        Format("GRN", await NextValueAsync("GRN_SEQ", ct));

    private static string Format(string prefix, long sequence) =>
        $"{prefix}_{sequence}";

    private async Task<long> NextValueAsync(
        string sequence,
        CancellationToken ct)
    {
        var sql = sequence switch
        {
            "PO_SEQ" => "SELECT PO_SEQ.NEXTVAL AS \"Value\" FROM DUAL",
            "GRN_SEQ" => "SELECT GRN_SEQ.NEXTVAL AS \"Value\" FROM DUAL",
            _ => throw new ArgumentOutOfRangeException(nameof(sequence))
        };

        var values = await db.Database
            .SqlQueryRaw<long>(sql)
            .ToListAsync(ct);

        return values.Single();
    }
}