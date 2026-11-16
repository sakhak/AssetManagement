using System.Text;
using AssetManagement.Application.Abstractions.Services;
using AssetManagement.Domain.Entities;
using AssetManagement.Infrastructure.Options;
using AssetManagement.Infrastructure.Persistence;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AssetManagement.Infrastructure.Logging;

public sealed class SystemLogWriter(
    AppDbContext db,
    IHostEnvironment env,
    IOptions<SystemLogOptions> options,
    ILogger<SystemLogWriter> logger) : ISystemLogWriter
{
    public async Task LogAsync(SystemLog log)
    {
        if (options.Value.WriteToDatabase) await WriteToDatabaseAsync(log);
        if (options.Value.WriteToFile) await WriteToFileAsync(log);
    }

    private async Task WriteToDatabaseAsync(SystemLog log)
    {
        try
        {
            db.SystemLogs.Add(new SystemLog
            {
                Id = log.Id,
                Module = Truncate(log.Module, 100),
                Action = Truncate(log.Action, 100),
                Url = Truncate(log.Url, 500),
                Method = Truncate(log.Method, 10),
                IpAddress = Truncate(log.IpAddress, 50),
                UserAgent = Truncate(log.UserAgent, 500),
                ResponseStatus = log.ResponseStatus,
                Duration = log.Duration,
                QueryParams = Truncate(log.QueryParams, 1000),
                RequestBody = Truncate(log.RequestBody, 4000),
                ResponseMessage = Truncate(log.ResponseMessage, 100),
                Description = Truncate(log.Description, 500),
                CreatedBy = Truncate(log.CreatedBy, 200),
                CreatedOn = log.CreatedOn
            });
            await db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to write system log to database");
        }
    }

    private async Task WriteToFileAsync(SystemLog log)
    {
        try
        {
            var dir = Path.Combine(env.ContentRootPath, options.Value.Directory);
            Directory.CreateDirectory(dir);
            var filePath = Path.Combine(dir, $"{log.CreatedOn:yyyy-MM-dd}.log");

            var sb = new StringBuilder();
            sb.AppendLine("────────────────────────────────────────────────────────────────────────────────");
            sb.AppendLine($"[{log.CreatedOn:yyyy-MM-dd HH:mm:ss}]  {log.Method} {log.Url}");
            sb.AppendLine($"  User      : {log.CreatedBy}");
            sb.AppendLine($"  IP        : {log.IpAddress}");

            if (!string.IsNullOrEmpty(log.QueryParams))
                sb.AppendLine($"  Query     : {log.QueryParams}");

            if (!string.IsNullOrEmpty(log.RequestBody))
                sb.AppendLine($"  Body      : {log.RequestBody}");

            sb.AppendLine($"  Response  : {log.ResponseStatus} {log.ResponseMessage}  ({log.Duration} ms)");
            sb.AppendLine();

            await File.AppendAllTextAsync(filePath, sb.ToString());
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to write system log to file");
        }
    }

    private static string? Truncate(string? value, int max) =>
        value is not null && value.Length > max ? value[..max] : value;
}
