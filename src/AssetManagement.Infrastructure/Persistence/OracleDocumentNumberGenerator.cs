using AssetManagement.Application.Abstractions.Services;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Persistence;

public sealed class OracleDocumentNumberGenerator(AppDbContext db) : IDocumentNumberGenerator
{
    public async Task<string> NextPurchaseOrderNumberAsync(CancellationToken ct) =>
        Format("PO", await NextValueAsync("PO_SEQ", ct));

    public async Task<string> NextGoodsReceiptNumberAsync(CancellationToken ct) =>
        Format("GRN", await NextValueAsync("GRN_SEQ", ct));

    private static string Format(string prefix, long sequence) => $"{prefix}_{sequence}";

    private Task<long> NextValueAsync(string sequence, CancellationToken ct) =>
        db.Database.SqlQueryRaw<long>($"SELECT {sequence}.NEXTVAL AS \"Value\" FROM DUAL").SingleAsync(ct);
}
