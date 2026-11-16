using System.Net;
using AssetManagement.Domain.Entities;
using AssetManagement.IntegrationTests.Support;

namespace AssetManagement.IntegrationTests;

public class MasterDataApiTests(ApiWebApplicationFactory factory) : IClassFixture<ApiWebApplicationFactory>
{
    [Fact]
    public async Task Departments_ReturnsActiveSettingsOrderedByName()
    {
        await factory.SeedAsync(db =>
        {
            var type = new SettingType { Code = "DEPARTMENT", NameEn = "Department", NameKh = "Department" };
            db.SettingType.Add(type);
            db.Setting.AddRange(
                new Setting { Code = "B", NameEn = "Zeta", NameKh = "Z", SettingTypeId = type.Id, SettingType = type },
                new Setting { Code = "A", NameEn = "Alpha", NameKh = "A", SettingTypeId = type.Id, SettingType = type });
            return Task.CompletedTask;
        });

        var response = await factory.CreateAuthenticatedClient().GetAsync("/api/MasterData/departments");
        var body = await response.ReadAsync();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.GetProperty("data").EnumerateArray().Select(x => x.GetProperty("nameEn").GetString())
            .Should().Equal("Alpha", "Zeta");
    }

    [Fact]
    public async Task Departments_WithoutToken_IsRejected()
    {
        var body = await (await factory.CreateClient().GetAsync("/api/MasterData/departments")).ReadAsync();

        body.GetProperty("succeeded").GetBoolean().Should().BeFalse();
    }
}
