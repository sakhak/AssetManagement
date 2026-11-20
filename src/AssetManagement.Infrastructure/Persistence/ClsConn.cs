using System.Data.Common;
using Microsoft.Extensions.Configuration;

namespace AssetManagement.Infrastructure.Persistence;

public static class ClsConn
{
    public static string GetOracleConnection(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("OracleConnection");
        if (string.IsNullOrEmpty(connectionString)) return string.Empty;

        var builder = new DbConnectionStringBuilder { ConnectionString = connectionString };

        try
        {
            if (!builder.TryGetValue("Password", out var encrypted) || encrypted is null) return string.Empty;

            builder["Password"] = ClsSecure.Decrypt(encrypted.ToString()!);

            return builder.ConnectionString;
        }
        catch (Exception)
        {
            return string.Empty;
        }
    }
}
