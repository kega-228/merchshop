using AutoMapper;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using WebApplication1.Models;
using WebApplication1.Models.DTO;
using WebApplication1.Service;

namespace WebApplication1.Controllers;

[ApiController]
[Authorize(AuthenticationSchemes = "Identity.Bearer", Roles = Roles.User)]
[Route("api/orders")]
public class OrderController(IMapper mapper,
    IOrderService service,
    IValidator<OrderItemUpdateDto> itemValidator) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    [HttpPost]
    public async Task<ActionResult<OrderDto>> CreateOrder()
    {
        var order = await service.AddNewOrderAsync(UserId); 
        return CreatedAtAction(
            nameof(GetOrderById),
            new { id = order.Id },
            new { id = order.Id });
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrderDto>> GetOrderById([FromRoute] int id)
    {
        try
        {
            var order = await service.GetByIdAsync(id, UserId);
            if (order == null) return NotFound();
            var orderDto = mapper.Map<OrderDto>(order);
            return Ok(orderDto);
        }
        catch (UnauthorizedAccessException) { return StatusCode(StatusCodes.Status403Forbidden); }
    }
    [HttpPost("{id:int}/items")]
    public async Task<ActionResult<OrderDto>> AddOrderItem([FromRoute] int id, [FromBody] OrderItemUpdateDto orderItemDto)
    {
        try
        {
            var order = await service.AddOrderItemAsync(id, orderItemDto.ProductId, orderItemDto.Quantity, UserId);
            if (order == null) return NotFound();
            if (order.Status != "Cart") return /*409*/ Conflict();
            var orderDto = mapper.Map<OrderDto>(order);
            return Ok(orderDto);
        }
        catch (UnauthorizedAccessException) { return StatusCode(StatusCodes.Status403Forbidden); }
        catch(ArgumentException e) { return BadRequest(e.Message); }
        catch(InvalidOperationException e) { return Conflict(e.Message); }
        catch(KeyNotFoundException e) { return NotFound(e.Message); }
    }
    [HttpDelete("{id:int}/items/{productId:int}")]
    public async Task<ActionResult<OrderDto>> DeleteOrderItem([FromRoute] int id, [FromRoute] int productId)
    {
        try
        {
            var result = await service.DeleteProductAsync(id, productId, UserId);

            if (result == null) return NotFound();
            var orderDto = mapper.Map<OrderDto>(result);
            return Ok(orderDto);
        }
        catch (UnauthorizedAccessException) { return StatusCode(StatusCodes.Status403Forbidden); }
        catch(InvalidOperationException e) { return Conflict(e.Message); }
        catch(KeyNotFoundException e) { return NotFound(e.Message); }
        catch(Exception e) { return BadRequest(e.Message); }
    }

    [HttpPut("{id:int}/items/reduce/{productId:int}")]
    public async Task<ActionResult<OrderDto>> ReduceByOne([FromRoute] int id, [FromRoute] int productId)
    {
        var updateOrderItem = new OrderItemUpdateDto
        {
            ProductId = productId,
            Quantity = -1
        };
        try
        {
            var order = await service.AddOrderItemAsync(id, productId, updateOrderItem.Quantity, UserId);
            if (order == null) return NotFound();
            var updatedOrder = await service.GetByIdAsync(id, UserId);
            var orderDto = mapper.Map<OrderDto>(order);
            return Ok(orderDto);
        }
        catch (UnauthorizedAccessException) { return StatusCode(StatusCodes.Status403Forbidden); }
        catch(ArgumentException e) { return BadRequest(e.Message); }
        catch(InvalidOperationException e) { return Conflict(e.Message); }
        catch(KeyNotFoundException e) { return NotFound(e.Message); }
    }
    [HttpPut("{id:int}/items/add/{productId:int}")]
    public async Task<ActionResult<OrderDto>> AddOne([FromRoute] int id, [FromRoute] int productId)
    {
        var updateOrderItem = new OrderItemUpdateDto
        {
            ProductId = productId,
            Quantity = 1
        };
        try
        {
            var order = await service.AddOrderItemAsync(id, productId, updateOrderItem.Quantity, UserId);
            if (order == null) return NotFound();
            var updatedOrder = await service.GetByIdAsync(id, UserId);
            var orderDto = mapper.Map<OrderDto>(updatedOrder);
            return Ok(orderDto);   
        }
        catch (UnauthorizedAccessException) { return StatusCode(StatusCodes.Status403Forbidden); }
        catch(ArgumentException e) { return BadRequest(e.Message); }
        catch(InvalidOperationException e) { return Conflict(e.Message); }
        catch(KeyNotFoundException e) { return NotFound(e.Message); }
        
    }
    [HttpPost("{id:int}/checkout")]
    public async Task<ActionResult<OrderDto>> Checkout([FromRoute] int id)
    {
        try
        {
            var order = await service.PlaceOrderAsync(id, UserId);
            if (order == null) return NotFound();
            var orderDto = mapper.Map<OrderDto>(order);
            return Ok(orderDto);
        }
        catch (UnauthorizedAccessException) { return StatusCode(StatusCodes.Status403Forbidden); }
        catch(InvalidOperationException e) { return Conflict(e.Message); }
        catch(KeyNotFoundException e) { return NotFound(e.Message); }
        catch(Exception e) { return BadRequest(e.Message); }
    }
    
    
}