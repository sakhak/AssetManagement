using AssetManagement.Web.Middleware;
using Microsoft.AspNetCore.Http;

namespace AssetManagement.UnitTests.Web;

public class AuditRulesTests
{
    [Theory]
    [InlineData("/Supplier/Create", "POST", true)]
    [InlineData("/api/PurchaseOrder/5/approve", "POST", true)]
    [InlineData("/api/Asset/3", "DELETE", true)]
    [InlineData("/Assets/Index", "GET", true)]
    [InlineData("/Reports/Run", "GET", true)]
    [InlineData("/Dashboard/Index", "GET", false)]
    [InlineData("/Supplier/Index", "GET", false)]
    [InlineData("/api/Auth/login", "POST", false)]
    [InlineData("/MicrosoftIdentity/Account/SignIn", "POST", false)]
    [InlineData("/health/ready", "GET", false)]
    [InlineData("/css/app.css", "POST", false)]
    [InlineData("/Supplier/Create", "OPTIONS", false)]
    public void ShouldLog_FollowsPolicy(string path, string method, bool expected) =>
        AuditRules.ShouldLog(new PathString(path), method).Should().Be(expected);

    [Theory]
    [InlineData("/Assets/Edit/4", "Asset")]
    [InlineData("/AssetMovements/Create", "Movement")]
    [InlineData("/api/PurchaseOrder/5", "Onboarding")]
    [InlineData("/api/DepreciationProfile", "Depreciation")]
    [InlineData("/Supplier/Edit/1", "Supplier")]
    [InlineData("/Unknown/Thing", "Unknown")]
    public void ModuleFor_MapsPathToModule(string path, string module) =>
        AuditRules.ModuleFor(new PathString(path)).Should().Be(module);

    [Theory]
    [InlineData("/Assets/Edit/4", "Edit/4")]
    [InlineData("/api/PurchaseOrder/5/approve", "5/approve")]
    [InlineData("/Supplier", "Index")]
    public void ActionFor_DropsModuleSegment(string path, string action) =>
        AuditRules.ActionFor(new PathString(path)).Should().Be(action);

    [Fact]
    public void RedactJson_MasksSensitiveValues_AndKeepsTheRest()
    {
        var redacted = AuditRules.RedactJson("{\"userName\":\"sam\",\"Password\":\"p@ss\",\"refreshToken\":\"abc\",\"qty\":3}");

        redacted.Should().Contain("\"userName\":\"sam\"").And.Contain("\"qty\":3");
        redacted.Should().NotContain("p@ss").And.NotContain("abc");
    }

    [Theory]
    [InlineData("Password", true)]
    [InlineData("client_secret", true)]
    [InlineData("__RequestVerificationToken", true)]
    [InlineData("Form.FullName", false)]
    public void IsSensitiveKey_DetectsCredentials(string key, bool expected) =>
        AuditRules.IsSensitiveKey(key).Should().Be(expected);
}
