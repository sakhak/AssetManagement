using AssetManagement.Application.Abstractions.Services;
using AssetManagement.Application.Contracts;
using AssetManagement.Domain.Entities;
using Dapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage;

namespace AssetManagement.Infrastructure.Persistence;

public sealed class DapperAssetSummaryReader(AppDbContext db) : IAssetSummaryReader
{
    public Task<TotalAssetsViewModel> GetAsync(CancellationToken ct)
    {
        var connection = db.Database.GetDbConnection();
        var transaction = db.Database.CurrentTransaction?.GetDbTransaction();

        return connection.QuerySingleAsync<TotalAssetsViewModel>(
            new CommandDefinition(BuildSql(db.Model), transaction: transaction, cancellationToken: ct));
    }

    internal static string BuildSql(IModel model)
    {
        var entity = model.FindEntityType(typeof(Asset))!;
        var table = entity.GetTableName()!;
        var schema = entity.GetSchema();
        var store = StoreObjectIdentifier.Table(table, schema);

        string Column(string property) => $"\"{entity.FindProperty(property)!.GetColumnName(store)}\"";
        var from = schema is null ? $"\"{table}\"" : $"\"{schema}\".\"{table}\"";

        return $"""
            SELECT
              NVL(SUM(CASE WHEN {Column(nameof(Asset.Deleted))} = 0 AND {Column(nameof(Asset.Currency))} = 'KHR' THEN {Column(nameof(Asset.PurchaseCost))} END), 0) AS TotalAssetsKhr,
              NVL(SUM(CASE WHEN {Column(nameof(Asset.Deleted))} = 0 AND {Column(nameof(Asset.Currency))} = 'USD' THEN {Column(nameof(Asset.PurchaseCost))} END), 0) AS TotalAssetsUsd,
              NVL(SUM(CASE WHEN {Column(nameof(Asset.Deleted))} = 0 THEN 1 ELSE 0 END), 0) AS TotalAssetsCount,
              NVL(SUM(CASE WHEN {Column(nameof(Asset.Deleted))} = 0 AND {Column(nameof(Asset.Status))} = 'Disposed' THEN 1 ELSE 0 END), 0) AS TotalAssetsDisposal,
              NVL(SUM(CASE WHEN {Column(nameof(Asset.Deleted))} = 1 THEN 1 ELSE 0 END), 0) AS TotalAssetsDeleted
            FROM {from}
            """;
    }
}
