using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Common.Messaging;
using AssetManagement.Application.Common.Models;
using AssetManagement.Domain.Entities;
using MediatR;

namespace AssetManagement.Application.Features.Audit;

public sealed record GetAuditLogsQuery(AuditLogFilter Filter, int PageNumber, int PageSize) : IQuery<PaginatedResult<SystemLog>>;

public sealed class GetAuditLogsQueryHandler(IUnitOfWork uow) : IRequestHandler<GetAuditLogsQuery, PaginatedResult<SystemLog>>
{
    public async Task<PaginatedResult<SystemLog>> Handle(GetAuditLogsQuery request, CancellationToken ct)
    {
        var (items, total) = await uow.SystemLogs.GetPagedAsync(request.Filter, request.PageNumber, request.PageSize, ct);
        return PaginatedResult<SystemLog>.Success(items, total, request.PageNumber, request.PageSize);
    }
}

public sealed record GetAuditModulesQuery : IQuery<List<string>>;

public sealed class GetAuditModulesQueryHandler(IUnitOfWork uow) : IRequestHandler<GetAuditModulesQuery, List<string>>
{
    public Task<List<string>> Handle(GetAuditModulesQuery request, CancellationToken ct) => uow.SystemLogs.GetModulesAsync(ct);
}
