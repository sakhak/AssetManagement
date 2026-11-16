using System.Security.Claims;
using static AssetManagement.Application.Common.Constants.ApplicationConstants;

namespace AssetManagement.Application.Common;

public static class ClaimsPrincipalExtensions
{
    public static string? GetUserRole(this ClaimsPrincipal principal) => principal.FindFirst(ClaimTypes.Role)?.Value;

    public static string[] GetRoles(this ClaimsPrincipal principal) =>
        principal.FindAll(ClaimTypes.Role).Select(x => x.Value).ToArray();

    public static string? GetBranchCode(this ClaimsPrincipal principal) => principal.FindFirst("BranchCode")?.Value;

    public static string? GetStaffId(this ClaimsPrincipal principal) => principal.FindFirst(ClaimType.StaffId)?.Value;

    public static string? GetUserName(this ClaimsPrincipal principal) => principal.FindFirst(ClaimTypes.Name)?.Value;

    public static List<string> GetUserPermAccess(this ClaimsPrincipal principal) =>
        principal.FindAll(ClaimKey.Permission).Select(x => x.Value).ToList();
}
