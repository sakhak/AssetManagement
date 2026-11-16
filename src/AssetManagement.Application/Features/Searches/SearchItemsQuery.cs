using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Common.Messaging;
using AssetManagement.Domain.Entities;
using MediatR;

namespace AssetManagement.Application.Features.Searches;

public sealed record SearchItemsQuery(string Term) : IQuery<List<Domain.Entities.Search>>;

public sealed class SearchItemsQueryHandler(IUnitOfWork uow) : IRequestHandler<SearchItemsQuery, List<Domain.Entities.Search>>
{
    public Task<List<Domain.Entities.Search>> Handle(SearchItemsQuery request, CancellationToken ct) =>
        uow.Searches.FindByNameAsync(request.Term, ct);
}
