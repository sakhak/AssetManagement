using System.Net;
using AssetManagement.IntegrationTests.Support;

namespace AssetManagement.IntegrationTests;

public class HealthCheckTests(ApiWebApplicationFactory factory) : IClassFixture<ApiWebApplicationFactory>
{
    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    [InlineData("/health")]
    public async Task HealthEndpoints_ReturnHealthy_WithoutAuthentication(string path)
    {
        var response = await factory.CreateClient().GetAsync(path);
        var body = await response.ReadAsync();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.GetProperty("status").GetString().Should().Be("Healthy");
    }

    [Fact]
    public async Task ReadyEndpoint_ReportsDatabaseCheck()
    {
        var body = await (await factory.CreateClient().GetAsync("/health/ready")).ReadAsync();

        body.GetProperty("checks").EnumerateArray().Select(c => c.GetProperty("name").GetString())
            .Should().Contain("oracle");
    }
}
