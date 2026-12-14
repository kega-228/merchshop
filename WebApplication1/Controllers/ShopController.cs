using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using WebApplication1.Models.DTO;
using WebApplication1.Models.Options;

namespace WebApplication1.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ShopController(IOptions<ShopInfoOptions> shopInfoOptions) : ControllerBase
{
    [HttpGet("info")]
    public async Task<IActionResult> GetInfo()
    {
        var shopInfo = shopInfoOptions.Value;
        return  Ok(new ShopInfoDto
        {
            Name = shopInfo.Name,
            Description = shopInfo.Description,
            ContactEmail = shopInfo.ContactEmail,
            ContactPhone = shopInfo.ContactPhone,
            Address = shopInfo.Address,
            ExchangeRate = shopInfo.ExchangeRate
        });
    }
}