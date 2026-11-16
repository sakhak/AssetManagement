using AssetManagement.Web.Api;

namespace AssetManagement.UnitTests.Web;

public class AppVersionTests
{
    [Theory]
    [InlineData("1.2.0", "1.2.0")]
    [InlineData("v1.2.3", "1.2.3")]
    [InlineData("1.2.0+45", "1.2.0")]
    [InlineData("2.0.0-beta.1", "2.0.0")]
    [InlineData("3", "3.0")]
    public void TryParse_AcceptsCommonFormats(string value, string expected)
    {
        AppVersion.TryParse(value, out var version).Should().BeTrue();
        version.Should().Be(Version.Parse(expected));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("1.x")]
    public void TryParse_RejectsGarbage(string? value) => AppVersion.TryParse(value, out _).Should().BeFalse();

    [Theory]
    [InlineData("1.1.9", "1.2.0", true)]
    [InlineData("1.2.0", "1.2.0", false)]
    [InlineData("1.2", "1.2.0", false)]
    [InlineData("1.10.0", "1.9.0", false)]
    [InlineData("1.2.0+3", "1.2.1", true)]
    [InlineData("junk", "1.0.0", false)]
    public void IsOlder_ComparesNumerically(string candidate, string reference, bool expected) =>
        AppVersion.IsOlder(candidate, reference).Should().Be(expected);
}
