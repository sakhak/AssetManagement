using System.Net;
using System.Net.Http.Json;
using AssetManagement.Domain.Entities;
using AssetManagement.IntegrationTests.Support;

namespace AssetManagement.IntegrationTests;

public class AssetApiTests(ApiWebApplicationFactory factory) : IClassFixture<ApiWebApplicationFactory>
{
    private static MultipartFormDataContent NewAssetForm(string name = "Laptop")
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent("A-100"), "AssetNumber" },
            { new StringContent(name), "AssetName" },
            { new StringContent("IT"), "Department" },
            { new StringContent("Work laptop"), "Description" },
            { new StringContent("In Use"), "Status" },
            { new StringContent("Head Office"), "Location" },
            { new StringContent("1200"), "PurchaseCost" }
        };
        return form;
    }

    [Fact]
    public async Task Create_ReturnsResultWithGeneratedSlug()
    {
        var client = factory.CreateAuthenticatedClient();

        var response = await client.PostAsync("/api/Asset", NewAssetForm());
        var body = await response.ReadAsync();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.GetProperty("succeeded").GetBoolean().Should().BeTrue();
        body.GetProperty("data").GetProperty("slug").GetString().Should().HaveLength(9);
        body.GetProperty("data").GetProperty("assetName").GetString().Should().Be("Laptop");
    }

    [Fact]
    public async Task Create_MissingRequiredField_ReturnsValidationProblemDetails()
    {
        var client = factory.CreateAuthenticatedClient();
        var form = new MultipartFormDataContent { { new StringContent("A-1"), "AssetNumber" } };

        var response = await client.PostAsync("/api/Asset", form);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        (await response.ReadAsync()).GetProperty("errors").EnumerateObject().Should().NotBeEmpty();
    }

    [Fact]
    public async Task Create_TooLongName_FailsFluentValidation_AsProblemDetails()
    {
        var client = factory.CreateAuthenticatedClient();

        var response = await client.PostAsync("/api/Asset", NewAssetForm(new string('x', 151)));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadAsync()).GetProperty("errors").EnumerateObject().Should().NotBeEmpty();
    }

    [Fact]
    public async Task GetById_Unknown_Returns404WithResultBody()
    {
        var response = await factory.CreateAuthenticatedClient().GetAsync("/api/Asset/99999");
        var body = await response.ReadAsync();

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        body.GetProperty("succeeded").GetBoolean().Should().BeFalse();
        body.GetProperty("status").GetInt32().Should().Be(404);
    }

    [Fact]
    public async Task List_ReturnsPagedResult_AndHonoursSearch()
    {
        await factory.SeedAsync(db =>
        {
            db.Assets.AddRange(
                new Asset { AssetNumber = "L-1", AssetName = "Search Target Alpha", Department = "IT", Description = "d", Status = "In Use", Location = "HO", Slug = "slugalpha" },
                new Asset { AssetNumber = "L-2", AssetName = "Other", Department = "IT", Description = "d", Status = "In Use", Location = "HO", Slug = "slugother" });
            return Task.CompletedTask;
        });

        var response = await factory.CreateAuthenticatedClient()
            .GetAsync("/api/Asset?searchBy=AssetName&search=target alpha&pageNumber=1&pageSize=5");
        var body = await response.ReadAsync();

        body.GetProperty("totalCount").GetInt32().Should().Be(1);
        body.GetProperty("data")[0].GetProperty("assetNumber").GetString().Should().Be("L-1");
        body.GetProperty("pageSize").GetInt32().Should().Be(5);
    }

    [Fact]
    public async Task Update_ThenDelete_Flow()
    {
        var client = factory.CreateAuthenticatedClient();
        var created = await (await client.PostAsync("/api/Asset", NewAssetForm())).ReadAsync();
        var id = created.GetProperty("data").GetProperty("id").GetInt32();

        var update = await client.PutAsJsonAsync($"/api/Asset/{id}", new
        {
            assetNumber = "A-200", assetName = "Renamed", department = "Ops", description = "changed",
            purchaseDate = DateTime.Today, purchaseCost = 10, status = "Available", location = "Branch"
        });
        var updated = await update.ReadAsync();

        update.StatusCode.Should().Be(HttpStatusCode.OK);
        updated.GetProperty("data").GetProperty("assetName").GetString().Should().Be("Renamed");

        var delete = await client.DeleteAsync($"/api/Asset/{id}");
        var afterDelete = await client.GetAsync($"/api/Asset/{id}");
        var deleteAgain = await client.DeleteAsync($"/api/Asset/{id}");

        delete.StatusCode.Should().Be(HttpStatusCode.OK);
        afterDelete.StatusCode.Should().Be(HttpStatusCode.NotFound);
        deleteAgain.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
