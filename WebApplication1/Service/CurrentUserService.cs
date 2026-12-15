using System.Security.Claims;
using WebApplication1.Models;
using Microsoft.AspNetCore.Identity;

namespace WebApplication1.Service;

public class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    public AppUser CurrentUser { get; private set; }

    public async Task<AppUser?> GetCurrentUserId(UserManager<AppUser> userManager)
    {
        var userIdClaim = httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userIdClaim == null && int.TryParse(userIdClaim, out int userId))
        {
            return new AppUser
            {
                Id = userId.ToString(),
            };
        }
        return null;
    }
}

public interface ICurrentUserService
{
    Task<AppUser?> GetCurrentUserId(UserManager<AppUser> userManager);
}