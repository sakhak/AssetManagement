using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Persistence.Repositories;

internal sealed class SearchRepository(AppDbContext db) : ISearchRepository
{
    public Task<List<Search>> FindByNameAsync(string term, CancellationToken ct) =>
        db.Searchs.Where(x => x.Name!.ToLower().Contains(term.ToLower())).ToListAsync(ct);
}
