using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Abstractions.Persistence;

public sealed record AuditLogFilter(
    DateTime? From, DateTime? To, string? User, string? Module, string? Method, string? Search, bool FailedOnly);

public interface ISystemLogRepository
{
    Task<(List<SystemLog> Items, int Total)> GetPagedAsync(AuditLogFilter filter, int pageNumber, int pageSize, CancellationToken ct);
    Task<List<string>> GetModulesAsync(CancellationToken ct);
}
