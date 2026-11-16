using System.Security.Claims;
using AssetManagement.Application.Common.Constants;
using AssetManagement.Application.Common.Messaging;
using AssetManagement.Application.Common.Models;
using AssetManagement.Application.Contracts;
using AssetManagement.Domain.Enums;
using MediatR;

namespace AssetManagement.Application.Features.Auth;

public sealed record GetCurrentUserProfileQuery(ClaimsPrincipal Principal) : IQuery<Result<LoginResponseViewModel>>;

public sealed class GetCurrentUserProfileQueryHandler
    : IRequestHandler<GetCurrentUserProfileQuery, Result<LoginResponseViewModel>>
{
    public Task<Result<LoginResponseViewModel>> Handle(GetCurrentUserProfileQuery request, CancellationToken ct)
    {
        var principal = request.Principal;
        if (principal.Identity?.IsAuthenticated != true)
            return Task.FromResult(Result<LoginResponseViewModel>.Fail("User is not authenticated.", HttpStatus.Unauthorized));

        var response = new LoginResponseViewModel
        {
            Email = principal.Identity.Name,
            DisplayName = principal.FindFirst("DisplayName")?.Value,
            StaffId = principal.FindFirst(ApplicationConstants.ClaimType.StaffId)?.Value,
            Department = principal.FindFirst("Department")?.Value,
            Position = principal.FindFirst("Position")?.Value,
            BranchName = principal.FindFirst("BranchName")?.Value,
            BranchCode = principal.FindFirst("BranchCode")?.Value,
            BranchShortName = principal.FindFirst("BranchShortName")?.Value,
            EmpCategory = principal.FindFirst("EmpCategory")?.Value,
            Status = principal.FindFirst("Status")?.Value,
            Proxy = principal.FindFirst("Proxy")?.Value,
            Roles = principal.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList(),
            Permissions = principal.FindAll(ApplicationConstants.ClaimKey.Permission).Select(c => c.Value).ToList()
        };

        return Task.FromResult(Result<LoginResponseViewModel>.Success(response, ApplicationConstants.MessageResponse.LoginSuccess));
    }
}
