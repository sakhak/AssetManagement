using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Persistence.Repositories;

internal sealed class SystemLogRepository(AppDbContext db) : ISystemLogRepository
{
    public async Task<(List<SystemLog> Items, int Total)> GetPagedAsync(
        AuditLogFilter filter, int pageNumber, int pageSize, CancellationToken ct)
    {
        IQueryable<SystemLog> query = db.SystemLogs.AsNoTracking();

        if (filter.From is { } from) query = query.Where(l => l.CreatedOn >= from);
        if (filter.To is { } to) query = query.Where(l => l.CreatedOn < to.Date.AddDays(1));
        if (!string.IsNullOrWhiteSpace(filter.User))
        {
            var user = filter.User.Trim().ToLower();
            query = query.Where(l => l.CreatedBy != null && l.CreatedBy.ToLower().Contains(user));
        }
        if (!string.IsNullOrWhiteSpace(filter.Module)) query = query.Where(l => l.Module == filter.Module);
        if (!string.IsNullOrWhiteSpace(filter.Method)) query = query.Where(l => l.Method == filter.Method);
        if (filter.FailedOnly) query = query.Where(l => l.ResponseStatus >= 400);
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLower();
            query = query.Where(l =>
                (l.Url != null && l.Url.ToLower().Contains(term)) ||
                (l.Description != null && l.Description.ToLower().Contains(term)) ||
                (l.Action != null && l.Action.ToLower().Contains(term)));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(l => l.CreatedOn)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public Task<List<string>> GetModulesAsync(CancellationToken ct) =>
        db.SystemLogs.AsNoTracking()
            .Where(l => l.Module != null)
            .Select(l => l.Module!)
            .Distinct()
            .OrderBy(m => m)
            .ToListAsync(ct);
}
