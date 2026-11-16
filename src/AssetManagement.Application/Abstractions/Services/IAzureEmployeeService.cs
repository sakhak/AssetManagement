using AssetManagement.Application.Abstractions.Models;

namespace AssetManagement.Application.Abstractions.Services;

public interface IAzureEmployeeService
{
    Task<EmployeeAzure?> GetEmployeeInfoAsync(string email, string accessToken);
    Task<EmployeeAzure?> GetMyEmployeeInfoAsync(string accessToken);
}
