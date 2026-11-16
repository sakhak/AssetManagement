using AssetManagement.Application.Abstractions.Models;
using System.Globalization;
using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Common.Mappings;
public static class UserMappings
{
    public static User ToUserFromHrisDto(this EmployeeHris employee, string? displayName, string email)
    {
        return new User
        {
            StaffId = employee.StaffId,
            BranchCode = employee.BranchCode,
            BranchName = employee.Branch,
            Courtesy = employee.Courtesy,
            FirstName = employee.FirstName,
            LastName = employee.LastName,
            KhmerName = employee.FullnameKh,
            Gender = employee.Gender,
            PostTitle = employee.PostTitle,
            Department = employee.Department,
            DisplayName = displayName,
            MaterialStatus = employee.MaritalStatus,
            DateJoin = employee.DateJoin,
            Mobile = employee.Mobile,
            Username = employee.LastName?.Trim().ToLower() + employee.FirstName?.Trim().ToLower(),
            Mail = email,
            DateResigned = !string.IsNullOrEmpty(employee.DateResigned) ? TryParseDate(employee.DateResigned) : null,
            EmpCategory = employee.EmpCategory,
        };
    }

    static DateTime? TryParseDate(string? dateStr)
    {
        if (DateTime.TryParseExact(dateStr, "MMM dd yyyy hh:mmtt", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsedDate))
        {
            return parsedDate;
        }
        return null;
    }

    public static User ToUserFromUser(this User user)
    {
        return new User
        {
            StaffId = user.StaffId,
            BranchCode = user.BranchCode,
            BranchName = user.BranchName,
            Courtesy = user.Courtesy,
            FirstName = user.FirstName,
            LastName = user.LastName,
            KhmerName = user.KhmerName,
            Gender = user.Gender,
            PostTitle = user.PostTitle,
            Department = user.Department,
            DisplayName = user.DisplayName,
            Username = user.Username,
            Mail = user.Mail,
            Mobile = user.Mobile,
            MaterialStatus = user.MaterialStatus,
            DateJoin = user.DateJoin,
            Updatedate = DateTime.Now
        };
    }
}
