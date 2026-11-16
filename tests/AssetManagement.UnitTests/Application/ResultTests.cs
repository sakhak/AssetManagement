using AssetManagement.Application.Common.Models;
using AssetManagement.Domain.Enums;

namespace AssetManagement.UnitTests.Application;

public class ResultTests
{
    [Fact]
    public void Success_HasOkStatusAndData()
    {
        var result = Result<int>.Success(5, "done");

        result.Succeeded.Should().BeTrue();
        result.Status.Should().Be(HttpStatus.OK);
        result.Data.Should().Be(5);
        result.Message.Should().Be("done");
    }

    [Fact]
    public void Fail_DefaultsToBadRequest() =>
        Result.Fail("nope").Status.Should().Be(HttpStatus.BadRequest);

    [Fact]
    public void Map_TransformsData_AndKeepsMetadata()
    {
        var mapped = Result<int>.Success(5, "ok").Map(x => x.ToString());

        mapped.Data.Should().Be("5");
        mapped.Message.Should().Be("ok");
    }

    [Fact]
    public void Map_OnFailure_DoesNotInvokeSelector()
    {
        var mapped = Result<int>.NotFound("missing").Map<string>(_ => throw new InvalidOperationException());

        mapped.Succeeded.Should().BeFalse();
        mapped.Status.Should().Be(HttpStatus.NotFound);
    }

    [Fact]
    public void Paginated_ComputesTotalPages()
    {
        var page = PaginatedResult<int>.Success([1, 2], count: 25, page: 2, pageSize: 10);

        page.TotalPages.Should().Be(3);
        page.HasPreviousPage.Should().BeTrue();
        page.HasNextPage.Should().BeTrue();
    }
}
