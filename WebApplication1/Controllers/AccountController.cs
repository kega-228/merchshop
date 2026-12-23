using WebApplication1.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WebApplication1.Models.DTO;
using Microsoft.AspNetCore.Authorization;
using WebApplication1.Service;

namespace WebApplication1.Controllers;

[ApiController]
[Route("/api/account")]
public class AccountController(UserManager<AppUser> userManager,
    SignInManager<AppUser> signInManager,
    ILogger<AccountController> logger,
    TokenService tokenService) : ControllerBase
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
            logger.LogWarning("Registration failed: {Errors}",
                string.Join(", ", result.Errors.Select(e => e.Code)));
            return BadRequest(result.Errors);
        }
        var roleResult = await userManager.AddToRoleAsync(user, Roles.User);
        if (!roleResult.Succeeded)
            logger.LogError("Role assignment failed for user {UserId}", user.Id);
        logger.LogInformation("User {UserId} registered", user.Id);
        return Ok(new { Message = "User created successfully" });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto loginDto)
    {
        
        var user = await userManager.FindByEmailAsync(loginDto.Email);
        if (user == null)
        {
            logger.LogWarning("Login failed: user not found");
            return  Unauthorized();
        }

        var result = await signInManager.CheckPasswordSignInAsync(user, loginDto.Password, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            logger.LogWarning("Login failed for user {UserId}", user.Id);
            return Unauthorized();
        }
        var token = await tokenService.GetTokenAsync(user);
        logger.LogInformation("User {UserId} logged in", user.Id);
        return Ok(new TokenDto { Token = token });
    }
}

