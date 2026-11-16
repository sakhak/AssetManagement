namespace AssetManagement.Application.Abstractions.Persistence;

public interface ISearchRepository
{
    Task<List<Domain.Entities.Search>> FindByNameAsync(string term, CancellationToken ct);
}
