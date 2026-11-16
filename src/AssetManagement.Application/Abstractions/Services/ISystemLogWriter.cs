using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Abstractions.Services;

public interface ISystemLogWriter
{
    Task LogAsync(SystemLog log);
}
