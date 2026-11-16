using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Abstractions.Models;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Persistence.Repositories;

internal sealed class ProxyDelegationRepository(AppDbContext db) : IProxyDelegationRepository
{
    public Task<ProxyDelegationInfo?> GetActiveAsync(string? staffId, DateTime today, CancellationToken ct) =>
        db.ProxyDelegations
            .Where(x => x.ProxyStaffId == staffId && x.StartDate!.Value.Date <= today && x.EndDate!.Value.Date >= today)
            .OrderByDescending(x => x.StartDate)
            .Select(x => new ProxyDelegationInfo(x.DelegatedRole, x.CreatedBy))
            .FirstOrDefaultAsync(ct);
}
