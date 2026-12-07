using System.Security.Claims;
using CarService.BLL.Common;

namespace CarService.Api.Auth;

public class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _accessor;

    public CurrentUser(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    private ClaimsPrincipal Principal =>
        _accessor.HttpContext?.User
        ?? throw new InvalidOperationException("Немає поточного HTTP-запиту");

    public int UserId => Principal.GetUserId();
    public string Role => Principal.FindFirstValue(AppClaims.Role) ?? string.Empty;
}