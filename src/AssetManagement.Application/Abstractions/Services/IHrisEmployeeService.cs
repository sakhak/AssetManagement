using AssetManagement.Application.Abstractions.Models;

namespace AssetManagement.Application.Abstractions.Services;

public interface IHrisEmployeeService
{
    Task<EmployeeHris?> GetEmployeeInfoAsync(string staffId);
}
