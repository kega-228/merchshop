using WebApplication1.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WebApplication1.Models.DTO;
using Microsoft.AspNetCore.Authorization;

namespace WebApplication1.Controllers;

[ApiController]
[Route("/api/account")]
public class AccountController(UserManager<AppUser> userManager,
    SignInManager<AppUser> signInManager) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto registerDto)
    {
        var user = new AppUser
        {
            UserName = registerDto.Email,
            Email = registerDto.Email,
            DisplayName = registerDto.DisplayName
        };
        var result = await userManager.CreateAsync(user, registerDto.Password);
        if (!result.Succeeded)
        {
            return BadRequest(result.Errors);
        }
        await userManager.AddToRoleAsync(user, Roles.User);
        return Ok(new { Message = "User created successfully" });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto loginDto)
    {
        signInManager.AuthenticationScheme = IdentityConstants.BearerScheme;
        
        var user = await userManager.FindByEmailAsync(loginDto.Email);
        if (user == null)
        {
            return  Unauthorized();
        }

        var result = await signInManager.PasswordSignInAsync(user, loginDto.Password, false, false);
        if (!result.Succeeded)
        {
            return Unauthorized();
        }
        return new EmptyResult();
    }
}

