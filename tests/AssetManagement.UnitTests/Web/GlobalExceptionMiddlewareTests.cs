using System.Text.Json;
using AssetManagement.Web.Middleware;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace AssetManagement.UnitTests.Web;

public class GlobalExceptionMiddlewareTests
{
    private static GlobalExceptionMiddleware Create(RequestDelegate next, string environment = "Production")
    {
        var env = Substitute.For<IHostEnvironment>();
        env.EnvironmentName.Returns(environment);
        return new GlobalExceptionMiddleware(next, NullLogger<GlobalExceptionMiddleware>.Instance, env);
    }

    private static DefaultHttpContext ApiContext()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/Asset";
        context.Response.Body = new MemoryStream();
        return context;
    }

    private static async Task<JsonElement> ReadBodyAsync(HttpContext context)
    {
        context.Response.Body.Position = 0;
        return (await JsonDocument.ParseAsync(context.Response.Body)).RootElement;
    }

    [Fact]
    public async Task ValidationException_BecomesValidationProblemDetails()
    {
        var context = ApiContext();
        var failures = new[] { new ValidationFailure("AssetName", "Name is required") };
        var middleware = Create(_ => throw new ValidationException(failures));

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be(400);
        context.Response.ContentType.Should().StartWith("application/problem+json");
        var body = await ReadBodyAsync(context);
        body.GetProperty("errors").GetProperty("AssetName")[0].GetString().Should().Be("Name is required");
        body.TryGetProperty("traceId", out _).Should().BeTrue();
    }

    [Fact]
    public async Task UnhandledException_Becomes500_WithoutLeakingDetails_InProduction()
    {
        var context = ApiContext();
        var middleware = Create(_ => throw new InvalidOperationException("secret"));

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be(500);
        var body = await ReadBodyAsync(context);
        body.TryGetProperty("detail", out var detail).Should().BeFalse(detail.ToString());
    }

    [Fact]
    public async Task UnhandledException_IncludesDetail_InDevelopment()
    {
        var context = ApiContext();
        var middleware = Create(_ => throw new InvalidOperationException("secret"), "Development");

        await middleware.InvokeAsync(context);

        (await ReadBodyAsync(context)).GetProperty("detail").GetString().Should().Be("secret");
    }

    [Fact]
    public async Task HtmlRequest_IsRethrown_ForErrorPageHandler()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/Assets";
        var middleware = Create(_ => throw new InvalidOperationException("boom"));

        var act = () => middleware.InvokeAsync(context);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }
}
