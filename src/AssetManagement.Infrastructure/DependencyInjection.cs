using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Abstractions.Services;
using AssetManagement.Infrastructure.ExternalServices;
using AssetManagement.Infrastructure.Identity;
using AssetManagement.Infrastructure.Logging;
using AssetManagement.Infrastructure.Options;
using AssetManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Net.Http.Headers;
using System.Net.Security;
using System.Security.Authentication;

namespace AssetManagement.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options => options.UseOracle(ClsConn.GetOracleConnection(configuration)));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IAssetSummaryReader, DapperAssetSummaryReader>();
        services.AddScoped<IDocumentNumberGenerator, OracleDocumentNumberGenerator>();

        services.AddOptionsWithValidation<JwtOptions>(configuration, JwtOptions.SectionName);
        services.AddOptionsWithValidation<HrisOptions>(configuration, HrisOptions.SectionName);
        services.AddOptions<SystemLogOptions>().Bind(configuration.GetSection(SystemLogOptions.SectionName));

        services.AddOptions<AssetManagement.Infrastructure.Idempotency.IdempotencyOptions>()
            .Bind(configuration.GetSection(AssetManagement.Infrastructure.Idempotency.IdempotencyOptions.SectionName));
        services.AddScoped<IIdempotencyStore, AssetManagement.Infrastructure.Idempotency.IdempotencyStore>();
        services.AddHostedService<AssetManagement.Infrastructure.Idempotency.IdempotencyCleanupService>();
        services.AddSingleton<IReportExporter, AssetManagement.Infrastructure.Reporting.ClosedXmlReportExporter>();
        services.AddScoped<IQrCodeService, QrCodeService>();
        services.AddScoped<IAzureEmployeeService, AzureEmployeeInfoService>();
        services.AddScoped<IHrisEmployeeService, HrisEmployeeInfoService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<ISystemLogWriter, SystemLogWriter>();

        services.AddScoped<IClaimsTransformation, ClaimsTransformationService>();
        services.AddSingleton<IAuthorizationPolicyProvider, DynamicAuthorizationPolicyProvider>();

        services.AddExternalHttpClients(configuration);

        services.AddHealthChecks().AddDbContextCheck<AppDbContext>("oracle", tags: ["ready"]);

        return services;
    }

    private static void AddOptionsWithValidation<T>(this IServiceCollection services, IConfiguration configuration, string section)
        where T : class
    {
        services.AddOptions<T>()
            .Bind(configuration.GetSection(section))
            .ValidateDataAnnotations()
            .ValidateOnStart();
    }

    private static void AddExternalHttpClients(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpClient(AzureEmployeeInfoService.ClientName, client =>
        {
            client.BaseAddress = new Uri("https://graph.microsoft.com/v1.0/users/");
            client.DefaultRequestHeaders.Add(HeaderNames.Accept, "application/json");
        });

        services.AddHttpClient(HrisEmployeeInfoService.ClientName, client =>
        {
            client.BaseAddress = new Uri(configuration[$"{HrisOptions.SectionName}:HRISUrl"] ?? new HrisOptions().BaseUrl);
            client.DefaultRequestHeaders.Add(HeaderNames.Accept, "application/json");
        }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
        {
            SslProtocols = SslProtocols.Tls12,
            ServerCertificateCustomValidationCallback = (_, _, _, errors) => errors == SslPolicyErrors.None
        });
    }
}
