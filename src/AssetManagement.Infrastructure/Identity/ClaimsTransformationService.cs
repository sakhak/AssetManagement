using AssetManagement.Domain.Entities;
using AssetManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using AssetManagement.Application.Common.Constants;
using System.Security.Claims;

namespace AssetManagement.Infrastructure.Identity;

public class ClaimsTransformationService(AppDbContext dbContext, ILogger<ClaimsTransformationService> logger) : IClaimsTransformation
{
    public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true)
        {
            return principal;
        }

        var email = principal.Identity?.Name;
        if (string.IsNullOrEmpty(email))
        {
            return principal;
        }
        var user = await dbContext.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Mail == email);
        if (user is null && principal.HasClaim("LocalLogin", "true"))
        {
            var username = principal.FindFirst("LocalUsername")?.Value;
            if (!string.IsNullOrWhiteSpace(username))
            {
                user = await dbContext.Users.AsNoTracking()
                    .FirstOrDefaultAsync(u => u.Username != null &&
                                              u.Username.Trim().ToUpper() == username.Trim().ToUpper());
            }
        }

        if (user == null)
        {
            return principal;
        }

        var today = DateTime.Now.Date;
        var proxy = await dbContext.ProxyDelegations
                .Where(x => x.ProxyStaffId == user.StaffId
                            && x.StartDate.Value.Date <= today
                            && x.EndDate.Value.Date >= today)
                .OrderByDescending(x => x.StartDate)
                .Select(x => new
                {
                    x.DelegatedRole,
                    x.CreatedBy
                })
                .FirstOrDefaultAsync();

        var branchCode = await dbContext.Branches
                .Where(s => s.BrShortName == user.BranchCode).AsNoTracking()
                .Select(b => b.BrCode)
                .FirstOrDefaultAsync();

        var userRoles = await dbContext.UserRoles
            .Where(ur => ur.UserId == user.Id).AsNoTracking()
            .Select(ur => ur.RoleId)
            .ToListAsync();

        if (userRoles.Count == 0)
        {
            return principal;
        }

        var roles = await dbContext.Roles
            .Where(r => userRoles.Contains(r.Id)).AsNoTracking()
            .Select(r => r.Name)
            .ToListAsync();

        if (roles.Count == 0 || principal.Identity == null)
            return principal;

        var identity = (ClaimsIdentity)principal.Identity;

        foreach (var role in roles.Where(role => !principal.HasClaim(ClaimTypes.Role, role)))
        {
            identity.AddClaim(new Claim(ClaimTypes.Role, role));
        }
       
        if (proxy != null && !string.IsNullOrEmpty(proxy.DelegatedRole))
        {
            string proxyClaimValue = proxy.DelegatedRole switch
            {
                "BM" => "Proxy-BM",
                "HFSA" => "Proxy-HFSA",
                _ => $"Proxy-{proxy.DelegatedRole}"
            };

            if (!identity.HasClaim("Proxy", proxyClaimValue))
            {
                identity.AddClaim(new Claim("Proxy", proxyClaimValue));
            }

            if (proxy.DelegatedRole == "HFSA")
            {
                identity.AddClaim(new Claim("Extra-EmpCate", "HSFA (Branch)"));
                identity.AddClaim(new Claim("Extra-ID", proxy.CreatedBy ?? ""));
            }
        }
        else
        {
            var firstRole = roles.FirstOrDefault();
            if (!string.IsNullOrEmpty(firstRole))
            {
                string proxyClaimValue = $"{firstRole}";

                if (!identity.HasClaim("Proxy", proxyClaimValue))
                {
                    identity.AddClaim(new Claim("Proxy", proxyClaimValue));
                }
            }
        }

        if (user.Active != null && !principal.HasClaim("Status", user.Active))
        {
            identity.AddClaim(new Claim("Status", user.Active ?? ""));
        }

        if (user.Active != null && !principal.HasClaim("Position", user.Active))
        {
            identity.AddClaim(new Claim("Position", user.PostTitle ?? ""));
        }

        if (user.Department != null && !principal.HasClaim("Department", user.Department))
        {
            identity.AddClaim(new Claim("Department", user.Department ?? ""));
        }

        if (user.StaffId != null && !principal.HasClaim("StaffId", user.StaffId))
        {
            identity.AddClaim(new Claim("StaffId", user.StaffId ?? ""));
        }

        if (user.Courtesy != null && !principal.HasClaim("Courtesy", user.Courtesy))
        {
            identity.AddClaim(new Claim("Courtesy", user.Courtesy ?? ""));
        }

        if (user.BranchName != null && !principal.HasClaim("Branch", user.BranchName))
        {
            identity.AddClaim(user.BranchName == "Head Office"
                ? new Claim("BranchName", user.Department ?? "")
                : new Claim("BranchName", user.BranchName ?? ""));
        }

        if (user.BranchCode != null && !principal.HasClaim("BranchShortName", user.BranchCode))
        {
            identity.AddClaim(new Claim("BranchShortName", user.BranchCode ?? ""));
        }

        if (user.DisplayName != null && !principal.HasClaim("DisplayName", user.DisplayName))
        {
            identity.AddClaim(new Claim("DisplayName", user.DisplayName ?? ""));
        }

        if (user.EmpCategory != null && !principal.HasClaim("EmpCategory", user.EmpCategory))
        {
            identity.AddClaim(new Claim("EmpCategory", user.EmpCategory ?? ""));
        }

        if (!string.IsNullOrEmpty(branchCode) && !principal.HasClaim("BranchCode", branchCode))
        {
            identity.AddClaim(new Claim("BranchCode", branchCode ?? ""));
        }
        else if (user.BranchName == "Head Office")
        {
            identity.AddClaim(new Claim("BranchCode", "800"));
        }
        // adding user permission by policy with function key
        await AddPermissionClaimsAsync(user.Username, userRoles, identity);
        return principal;
    }

    private async Task AddPermissionClaimsAsync(string? username, List<int> userRoles, ClaimsIdentity identity)
    {
        try
        {
            var roleNames = await dbContext.Roles.Where(r => userRoles.Contains(r.Id)).Select(r => r.Name).ToListAsync();
            if (roleNames.Count == 0)
            {
                logger.LogInformation("No roles found for role ids {RoleIds}", userRoles);
                return;
            }

            var policyGroups = await dbContext.RolePolicyGroups
                .Where(rp => roleNames.Contains(rp.RoleName))
                .Select(rp => rp.PlcGroupKey)
                .ToListAsync();
            if (policyGroups.Count == 0)
            {
                logger.LogInformation("No role policy groups found for roles {Roles}", roleNames);
                return;
            }

            var functionKeys = await dbContext.GroupAccessFunctions
                .Where(p => policyGroups.Contains(p.PlcGroupKey) ||
                            !string.IsNullOrEmpty(p.PlcGroupKey) &&
                            !string.IsNullOrEmpty(username) &&
                            p.PlcGroupKey == username.Trim())
                .Select(p => p.FunctionKey)
                .ToListAsync();

            foreach (var key in functionKeys)
                identity.AddClaim(new Claim(ApplicationConstants.ClaimKey.Permission, key));
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to load permission claims");
        }
    }
}
