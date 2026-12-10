using Microsoft.AspNetCore.Identity;

namespace MerchShopP41.Models;

public class AppUser : IdentityUser
{
    public string DisplayName { get; set; } = string.Empty;
}