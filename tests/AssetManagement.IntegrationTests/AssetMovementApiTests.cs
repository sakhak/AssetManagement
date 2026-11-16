using System.Net;
using System.Net.Http.Json;
using AssetManagement.Domain.Entities;
using AssetManagement.IntegrationTests.Support;

namespace AssetManagement.IntegrationTests;

public class AssetMovementApiTests(ApiWebApplicationFactory factory) : IClassFixture<ApiWebApplicationFactory>
{
    private async Task<int> SeedAssetAsync()
    {
        var asset = new Asset
        {
            AssetNumber = Guid.NewGuid().ToString("N")[..8], AssetName = "Laptop", Department = "IT", Description = "d",
            Status = "In Use", Location = "Head Office", Slug = Guid.NewGuid().ToString("N")[..9], PurchaseCost = 900,
            PurchaseDate = DateTime.Now.AddYears(-1)
        };
        await factory.SeedAsync(db => { db.Assets.Add(asset); return Task.CompletedTask; });
        return asset.Id;
    }

    [Fact]
    public async Task CreateTransfer_ThenFetchDetails()
    {
        var assetId = await SeedAssetAsync();
        var client = factory.CreateAuthenticatedClient();

        var create = await client.PostAsJsonAsync("/api/AssetMovement", new
        {
            assetId, movementType = "Transfer", approvalRequired = false, sourceLocation = "Head Office",
            destinationLocation = "Branch A", currentCustodian = "Alice"
        });
        var created = await create.ReadAsync();

        create.StatusCode.Should().Be(HttpStatusCode.OK);
        created.GetProperty("data").GetProperty("status").GetString().Should().Be("Pending");
        var movementId = created.GetProperty("data").GetProperty("id").GetInt32();

        var details = await (await client.GetAsync($"/api/AssetMovement/{movementId}")).ReadAsync();

        details.GetProperty("data").GetProperty("assetMovement").GetProperty("asset").GetProperty("assetName")
            .GetString().Should().Be("Laptop");
    }

    [Fact]
    public async Task Create_MissingRequiredFields_ReturnsValidationProblem()
    {
        var response = await factory.CreateAuthenticatedClient()
            .PostAsJsonAsync("/api/AssetMovement", new { assetId = 1 });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task Create_ForUnknownAsset_ReturnsProblemDetails500()
    {
        var response = await factory.CreateAuthenticatedClient().PostAsJsonAsync("/api/AssetMovement", new
        {
            assetId = 98765, movementType = "Transfer", sourceLocation = "A", destinationLocation = "B", currentCustodian = "C"
        });
        var body = await response.ReadAsync();

        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        body.GetProperty("title").GetString().Should().Be("An unexpected error occurred.");
        body.TryGetProperty("traceId", out _).Should().BeTrue();
    }

    [Fact]
    public async Task GetById_Unknown_Returns404()
    {
        var response = await factory.CreateAuthenticatedClient().GetAsync("/api/AssetMovement/424242");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task List_SupportsStatusFilter()
    {
        var assetId = await SeedAssetAsync();
        var client = factory.CreateAuthenticatedClient();
        await client.PostAsJsonAsync("/api/AssetMovement", new
        {
            assetId, movementType = "Transfer", approvalRequired = false, sourceLocation = "A", destinationLocation = "B", currentCustodian = "C"
        });

        var pending = await (await client.GetAsync("/api/AssetMovement?filter=Pending")).ReadAsync();
        var dispatched = await (await client.GetAsync("/api/AssetMovement?filter=Dispatched")).ReadAsync();

        pending.GetProperty("totalCount").GetInt32().Should().BeGreaterThan(0);
        dispatched.GetProperty("totalCount").GetInt32().Should().Be(0);
    }
}
