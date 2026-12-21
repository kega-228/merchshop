using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models.Options;

public class TokenOptions
{
    public const string SectionName = "Jwt";

    [Required(ErrorMessage = "Jwt:Key is required")]
    [MinLength(32, ErrorMessage = "Jwt:Key must be at least 32 characters long")]
    public string Key { get; set; } = "";

    [Required(ErrorMessage = "Jwt:Issuer is required")]
    public string Issuer { get; set; } = "";

    [Required(ErrorMessage = "Jwt:Audience is required")]
    public string Audience { get; set; } = "";

    [Range(1, int.MaxValue, ErrorMessage = "Jwt:ExpiresInMinutes must be greater than 0")]
    public int ExpiresInMinutes { get; set; }
}
