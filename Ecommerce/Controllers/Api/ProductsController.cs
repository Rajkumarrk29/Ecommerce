using Ecommerce.DTOs.Products;
using Ecommerce.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce.Controllers.Api;

[ApiController]
[Route("api/products")]
public sealed class ProductsController(IProductService productService, ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProductListItemDto>>> GetProducts(
        [FromQuery] string? search,
        [FromQuery] string? category,
        [FromQuery] string? size,
        [FromQuery] string? color,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice)
    {
        return Ok(await productService.GetProductsAsync(
            currentUser.UserId,
            search,
            category,
            size,
            color,
            minPrice,
            maxPrice));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductDetailsDto>> GetProduct(int id)
    {
        var product = await productService.GetProductAsync(id, currentUser.UserId);
        return product is null ? NotFound(new { message = "Product was not found." }) : Ok(product);
    }

    [Authorize]
    [HttpGet("wishlist")]
    public async Task<ActionResult<IReadOnlyList<ProductListItemDto>>> GetWishlist()
    {
        return Ok(await productService.GetWishlistAsync(currentUser.UserId));
    }

    [Authorize]
    [HttpPost("{id:int}/like")]
    public async Task<ActionResult<ProductDetailsDto>> ToggleLike(int id)
    {
        var product = await productService.ToggleLikeAsync(id, currentUser.UserId);
        return product is null ? NotFound(new { message = "Product was not found." }) : Ok(product);
    }
}
