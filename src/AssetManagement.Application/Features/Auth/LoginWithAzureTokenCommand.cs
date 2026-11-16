using AssetManagement.Application.Abstractions.Models;
using AssetManagement.Application.Abstractions.Persistence;
using AssetManagement.Application.Abstractions.Services;
using AssetManagement.Application.Common.Constants;
using AssetManagement.Application.Common.Messaging;
using AssetManagement.Application.Common.Models;
using AssetManagement.Application.Contracts;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Logging;

namespace AssetManagement.Application.Features.Auth;

public sealed record LoginWithAzureTokenCommand(string Token) : ICommand<Result<LoginResponseViewModel>>;

public sealed class LoginWithAzureTokenCommandHandler(
    IUnitOfWork uow,
    IAzureEmployeeService azureService,
    IHrisEmployeeService hrisService,
    IJwtTokenService jwtTokenService,
    ILogger<LoginWithAzureTokenCommandHandler> logger)
    : IRequestHandler<LoginWithAzureTokenCommand, Result<LoginResponseViewModel>>
{
    public async Task<Result<LoginResponseViewModel>> Handle(LoginWithAzureTokenCommand request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Token))
            return Result<LoginResponseViewModel>.Fail("Token is missing.", HttpStatus.BadRequest);

        EmployeeAzure? azureEmployee;
        try
        {
            azureEmployee = await azureService.GetMyEmployeeInfoAsync(request.Token);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Graph /me call failed");
            return Result<LoginResponseViewModel>.Fail("Failed to reach Azure AD.", HttpStatus.InternalServerError);
        }

        if (azureEmployee is null)
            return Result<LoginResponseViewModel>.Fail("Invalid or expired Azure token.", HttpStatus.Unauthorized);

        if (string.IsNullOrWhiteSpace(azureEmployee.EmployeeId))
            return Result<LoginResponseViewModel>.Fail(
                $"Your email = {azureEmployee.UserPrincipalName} don't have employee id, please contact helpdesk.",
                HttpStatus.BadRequest);

        var staffId = azureEmployee.EmployeeId.Trim().PadLeft(6, '0');

        EmployeeHris? hrisEmployee;
        try
        {
            hrisEmployee = await hrisService.GetEmployeeInfoAsync(staffId);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "HRIS lookup failed staffId={StaffId}", staffId);
            return Result<LoginResponseViewModel>.Fail("Failed to reach HRIS.", HttpStatus.InternalServerError);
        }

        if (hrisEmployee is null)
            return Result<LoginResponseViewModel>.Fail("Staff not found in HRIS.", HttpStatus.NotFound);

        var user = await uow.Users.GetByStaffIdAsync(staffId, ct);
        var isNewUser = user is null;
        user ??= new User { StaffId = staffId };

        user.Courtesy = hrisEmployee.Courtesy;
        user.FirstName = hrisEmployee.FirstName;
        user.LastName = hrisEmployee.LastName;
        user.PostTitle = hrisEmployee.PostTitle;
        user.Department = hrisEmployee.Department;
        user.BranchName = hrisEmployee.Branch;
        user.BranchCode = hrisEmployee.BranchCode;
        user.EmpCategory = hrisEmployee.EmpCategory;
        user.Mail = azureEmployee.UserPrincipalName;
        user.Mobile = hrisEmployee.Mobile;
        user.DisplayName = azureEmployee.DisplayName;
        user.Active = "Y";
        user.Updatedate = DateTime.Now;
        user.LastLogin = DateTime.Now;

        if (isNewUser)
        {
            user.Createdate = DateTime.Now;
            uow.Users.Add(user);
        }

        await uow.SaveChangesAsync(ct);

        var tokenPair = jwtTokenService.GenerateToken(user);

        return Result<LoginResponseViewModel>.Success(new LoginResponseViewModel
        {
            Email = user.Mail,
            DisplayName = user.DisplayName,
            StaffId = user.StaffId,
            Department = user.Department,
            Position = user.PostTitle,
            BranchName = user.BranchName,
            BranchCode = user.BranchCode,
            EmpCategory = user.EmpCategory,
            AccessToken = tokenPair.AccessToken,
            RefreshToken = tokenPair.RefreshToken
        }, ApplicationConstants.MessageResponse.LoginSuccess);
    }
}
