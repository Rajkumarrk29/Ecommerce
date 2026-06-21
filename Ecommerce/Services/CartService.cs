using Ecommerce.Data;
using Ecommerce.DTOs.Cart;
using Ecommerce.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Services;

public interface ICartService
{
    Task<CartSummaryDto> GetCartAsync(int userId);
    Task<CartSummaryDto> AddAsync(int userId, AddCartItemRequest request);
    Task<CartSummaryDto> RemoveAsync(int userId, int productId);
    Task<CartSummaryDto> ClearAsync(int userId);
}

public sealed class CartService(AppDbContext db) : ICartService
{
    public async Task<CartSummaryDto> GetCartAsync(int userId)
    {
        var items = await db.CartItems
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.UpdatedUtc)
            .Select(x => new CartItemDto(
                x.Id,
                x.ProductId,
                x.Product.Name,
                x.Product.ImageUrl,
                x.Product.Price,
                x.Quantity,
                x.Product.Price * x.Quantity))
            .ToListAsync();

        return new CartSummaryDto(items, items.Sum(x => x.Quantity), items.Sum(x => x.LineTotal));
    }

    public async Task<CartSummaryDto> AddAsync(int userId, AddCartItemRequest request)
    {
        if (request.Quantity < 1 || request.Quantity > 10)
        {
            throw new InvalidOperationException("Quantity must be between 1 and 10.");
        }

        var product = await db.Products.SingleOrDefaultAsync(x => x.Id == request.ProductId && x.IsActive);
        if (product is null)
        {
            throw new KeyNotFoundException("Product was not found.");
        }

        if (product.StockQuantity < request.Quantity)
        {
            throw new InvalidOperationException("Requested quantity is not available.");
        }

        var item = await db.CartItems.SingleOrDefaultAsync(x => x.UserId == userId && x.ProductId == request.ProductId);
        if (item is null)
        {
            db.CartItems.Add(new CartItem
            {
                UserId = userId,
                ProductId = request.ProductId,
                Quantity = request.Quantity
            });
        }
        else
        {
            item.Quantity = Math.Min(item.Quantity + request.Quantity, product.StockQuantity);
            item.UpdatedUtc = DateTime.UtcNow;
        }

        await db.SaveChangesAsync();
        return await GetCartAsync(userId);
    }

    public async Task<CartSummaryDto> RemoveAsync(int userId, int productId)
    {
        var item = await db.CartItems.SingleOrDefaultAsync(x => x.UserId == userId && x.ProductId == productId);
        if (item is not null)
        {
            db.CartItems.Remove(item);
            await db.SaveChangesAsync();
        }

        return await GetCartAsync(userId);
    }

    public async Task<CartSummaryDto> ClearAsync(int userId)
    {
        await db.CartItems.Where(x => x.UserId == userId).ExecuteDeleteAsync();
        return await GetCartAsync(userId);
    }
}
