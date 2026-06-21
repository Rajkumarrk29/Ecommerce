using Ecommerce.DTOs.Cart;
using Ecommerce.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce.Controllers.Api;

[Authorize]
[ApiController]
[Route("api/cart")]
public sealed class CartController(ICartService cartService, ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<CartSummaryDto>> GetCart()
    {
        return Ok(await cartService.GetCartAsync(currentUser.UserId));
    }

    [HttpPost("items")]
    public async Task<ActionResult<CartSummaryDto>> AddItem(AddCartItemRequest request)
    {
        try
        {
            return Ok(await cartService.AddAsync(currentUser.UserId, request));
        }
        catch (Exception ex) when (ex is InvalidOperationException or KeyNotFoundException)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("items/{productId:int}")]
    public async Task<ActionResult<CartSummaryDto>> RemoveItem(int productId)
    {
        return Ok(await cartService.RemoveAsync(currentUser.UserId, productId));
    }

    [HttpDelete]
    public async Task<ActionResult<CartSummaryDto>> Clear()
    {
        return Ok(await cartService.ClearAsync(currentUser.UserId));
    }
}
