using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using WebApplication1.Service;
using WebApplication1.Models;
using WebApplication1.Models.DTO;

namespace WebApplication1.Controllers;

[ApiController]
[Route("api/products")]
public class ProductController(IProductService productService, IMapper mapper)
    : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ICollection<ProductDTO>>> GetAll()
    {
        var products = await productService.GetAllAsync();
        var productDtos = mapper.Map<List<ProductDTO>>(products);
        return Ok(productDtos);
    }
    
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductDTO>> GetById(int id)
    {
        var product = await productService.GetByIdAsync(id);
        if (product == null) return NotFound();
        var productDto = mapper.Map<ProductDTO>(product);
        return Ok(productDto);
    }
    
    [HttpPost]
    public async Task<ActionResult<ProductDTO>> AddNewProduct(ProductDTO productDto)
    {
        var product = mapper.Map<Product>(productDto);
        var newProduct = await productService.AddNewProductAsync(product);
        var productDtoNew = mapper.Map<ProductDTO>(newProduct);
        return Ok(productDtoNew);
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult<bool>> DeleteProduct([FromRoute] int id)
    {
        var result = await productService.DeleteProductAsync(id);
        if (!result) return NotFound();
        return Ok(result);
    }
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ProductDTO>> UpdateProduct([FromRoute] int id, [FromBody] ProductUpdateDto productUpdateDto)
    {
        var product = await productService.UpdateProductAsync(productUpdateDto.Name, productUpdateDto.IsAvailable, productUpdateDto.Price, id);
        if (product == null) return NotFound();
        var productDtoUpdated = mapper.Map<ProductDTO>(product);
        return Ok(productDtoUpdated);
    }
}