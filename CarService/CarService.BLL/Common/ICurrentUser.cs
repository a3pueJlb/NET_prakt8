using CarService.DAL.Entities;

namespace CarService.BLL.Common;

public interface ICurrentUser
{
    int UserId { get; }
    string Role { get; }
}

public static class CurrentUserExtensions
{
    public static bool IsStaff(this ICurrentUser user) =>
        user.Role is RoleNames.Staff or RoleNames.Admin;
}