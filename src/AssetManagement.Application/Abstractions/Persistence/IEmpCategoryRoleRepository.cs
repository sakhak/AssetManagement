using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Abstractions.Persistence;

public interface IEmpCategoryRoleRepository
{
    Task<List<EmpCategoryRole>> GetActiveAsync(CancellationToken ct);
    Task<EmpCategoryRole?> FindAsync(int id, CancellationToken ct);
    Task<string?> GetRoleNameByCategoryAsync(string? empCategory, CancellationToken ct);
    Task<int> GetMaxIdAsync(CancellationToken ct);
    void Add(EmpCategoryRole categoryRole);
    void Update(EmpCategoryRole categoryRole);
}
