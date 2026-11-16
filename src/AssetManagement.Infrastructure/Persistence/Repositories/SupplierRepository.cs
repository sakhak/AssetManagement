using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Persistence.Repositories;

internal sealed class SupplierRepository(AppDbContext db) : ISupplierRepository
{
    public async Task<(List<Supplier> Items, int Total)> GetPagedAsync(
        string? search, BaseStatus? status, int pageNumber, int pageSize, CancellationToken ct)
    {
        IQueryable<Supplier> query = db.Supplier.AsNoTracking().Where(s => s.Status != BaseStatus.Deleted);

        if (status.HasValue) query = query.Where(s => s.Status == status.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(s =>
                s.FullName.ToLower().Contains(term) ||
                (s.ContactPerson != null && s.ContactPerson.ToLower().Contains(term)) ||
                (s.PhoneNumber != null && s.PhoneNumber.ToLower().Contains(term)) ||
                (s.Email != null && s.Email.ToLower().Contains(term)) ||
                s.AddressLine1.ToLower().Contains(term));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(s => s.FullName)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task<SupplierCounts> GetCountsAsync(CancellationToken ct)
    {
        var active = await db.Supplier.CountAsync(s => s.Status == BaseStatus.Active, ct);
        var inactive = await db.Supplier.CountAsync(s => s.Status == BaseStatus.Inactive, ct);
        return new SupplierCounts(active + inactive, active, inactive);
    }

    public Task<List<Supplier>> GetActiveAsync(CancellationToken ct) =>
        db.Supplier.AsNoTracking().Where(s => s.Status == BaseStatus.Active).OrderBy(s => s.FullName).ToListAsync(ct);

    public async Task<Supplier?> FindAsync(Guid id, CancellationToken ct) => await db.Supplier.FindAsync([id], ct);

    public async Task<bool> ExistsAsync(string fullName, string? phoneNumber, Guid? excludeId, CancellationToken ct)
    {
        var name = fullName.Trim().ToLower();
        var phone = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim();

        return await db.Supplier.CountAsync(s =>
            s.Status != BaseStatus.Deleted
            && s.FullName.ToLower() == name
            && s.PhoneNumber == phone
            && (excludeId == null || s.Id != excludeId), ct) > 0;
    }

    public void Add(Supplier supplier) => db.Supplier.Add(supplier);
}
