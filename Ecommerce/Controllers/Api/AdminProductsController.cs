using Ecommerce.DTOs.Products;
using Ecommerce.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce.Controllers.Api;

[Authorize(Roles = "Admin")]
[ApiController]
[Route("api/admin/products")]
public sealed class AdminProductsController(IProductService productService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProductEditorDto>>> GetProducts()
    {
        return Ok(await productService.GetProductsForAdminAsync());
    }

    [HttpPost]
    public async Task<ActionResult<ProductEditorDto>> Create(UpsertProductRequest request)
    {
        try
        {
            var product = await productService.CreateAsync(request);
            return CreatedAtAction(nameof(GetProducts), new { id = product.Id }, product);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ProductEditorDto>> Update(int id, UpsertProductRequest request)
    {
        try
        {
            var product = await productService.UpdateAsync(id, request);
            return product is null ? NotFound(new { message = "Product was not found." }) : Ok(product);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
