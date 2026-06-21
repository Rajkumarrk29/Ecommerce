using Ecommerce.Data;
using Ecommerce.DTOs.Products;
using Ecommerce.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Services;

public interface IProductService
{
    Task<IReadOnlyList<ProductListItemDto>> GetProductsAsync(
        int userId,
        string? search,
        string? category,
        string? size,
        string? color,
        decimal? minPrice,
        decimal? maxPrice);

    Task<IReadOnlyList<ProductListItemDto>> GetWishlistAsync(int userId);
    Task<ProductDetailsDto?> GetProductAsync(int id, int userId);
    Task<ProductDetailsDto?> ToggleLikeAsync(int productId, int userId);
    Task<IReadOnlyList<ProductEditorDto>> GetProductsForAdminAsync();
    Task<ProductEditorDto> CreateAsync(UpsertProductRequest request);
    Task<ProductEditorDto?> UpdateAsync(int id, UpsertProductRequest request);
}

public sealed class ProductService(AppDbContext db) : IProductService
{
    public async Task<IReadOnlyList<ProductListItemDto>> GetProductsAsync(
    int userId,
    string? search,
    string? category,
    string? size,
    string? color,
    decimal? minPrice,
    decimal? maxPrice)
    {
        var query = db.Products
            .AsNoTracking()
            .Where(x => x.IsActive);

        // Search
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();

            query = query.Where(x =>
                x.Name.ToLower().Contains(term) ||
                x.Category.ToLower().Contains(term) ||
                x.Brand.ToLower().Contains(term) ||
                x.Color.ToLower().Contains(term) ||
                x.Size.ToLower().Contains(term) ||
                x.Description.ToLower().Contains(term));
        }

        // Category
        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(x => x.Category == category);
        }

        // Size
        if (!string.IsNullOrWhiteSpace(size))
        {
            query = query.Where(x => x.Size == size);
        }

        // Color
        if (!string.IsNullOrWhiteSpace(color))
        {
            query = query.Where(x => x.Color == color);
        }

        // Min Price
        if (minPrice.HasValue)
        {
            query = query.Where(x => x.Price >= minPrice.Value);
        }

        // Max Price
        if (maxPrice.HasValue)
        {
            query = query.Where(x => x.Price <= maxPrice.Value);
        }

        return await query
            .OrderBy(x => x.Name)
            .Select(x => new ProductListItemDto(
                x.Id,
                x.Name,
                x.Category,
                x.Brand,
                x.Size,
                x.Color,
                x.ImageUrl,
                x.Price,
                x.CompareAtPrice,
                x.StockQuantity,
                x.Likes.Count,
                userId > 0 &&
                x.Likes.Any(like => like.UserId == userId)))
            .ToListAsync();
    }

    public async Task<IReadOnlyList<ProductListItemDto>> GetWishlistAsync(int userId)
    {
        return await db.Products
            .AsNoTracking()
            .Where(x => x.IsActive && x.Likes.Any(like => like.UserId == userId))
            .OrderBy(x => x.Name)
            .Select(x => new ProductListItemDto(
                x.Id,
                x.Name,
                x.Category,
                x.Brand,
                x.Size,
                x.Color,
                x.ImageUrl,
                x.Price,
                x.CompareAtPrice,
                x.StockQuantity,
                x.Likes.Count,
                true))
            .ToListAsync();
    }

    public async Task<ProductDetailsDto?> GetProductAsync(int id, int userId)
    {
        return await db.Products
            .AsNoTracking()
            .Where(x => x.Id == id && x.IsActive)
            .Select(x => new ProductDetailsDto(
                x.Id,
                x.Name,
                x.Category,
                x.Brand,
                x.Size,
                x.Color,
                x.Description,
                x.ImageUrl,
                x.Price,
                x.CompareAtPrice,
                x.StockQuantity,
                x.Likes.Count,
                userId > 0 && x.Likes.Any(like => like.UserId == userId)))
            .SingleOrDefaultAsync();
    }

    public async Task<ProductDetailsDto?> ToggleLikeAsync(int productId, int userId)
    {
        var productExists = await db.Products.AnyAsync(x => x.Id == productId && x.IsActive);
        if (!productExists)
        {
            return null;
        }

        var existingLike = await db.ProductLikes.FindAsync(userId, productId);
        if (existingLike is null)
        {
            db.ProductLikes.Add(new() { UserId = userId, ProductId = productId });
        }
        else
        {
            db.ProductLikes.Remove(existingLike);
        }

        await db.SaveChangesAsync();
        return await GetProductAsync(productId, userId);
    }

    public async Task<IReadOnlyList<ProductEditorDto>> GetProductsForAdminAsync()
    {
        return await db.Products
            .AsNoTracking()
            .OrderBy(x => x.Category)
            .ThenBy(x => x.Name)
            .Select(x => new ProductEditorDto(
                x.Id,
                x.Name,
                x.Category,
                x.Brand,
                x.Size,
                x.Color,
                x.Description,
                x.ImageUrl,
                x.Price,
                x.CompareAtPrice,
                x.StockQuantity,
                x.IsActive,
                x.Likes.Count))
            .ToListAsync();
    }

    public async Task<ProductEditorDto> CreateAsync(UpsertProductRequest request)
    {
        var product = new Product
        {
            Name = request.Name.Trim(),
            Category = request.Category.Trim(),
            Brand = request.Brand.Trim(),
            Size = request.Size.Trim(),
            Color = request.Color.Trim(),
            Description = request.Description.Trim(),
            ImageUrl = request.ImageUrl.Trim(),
            Price = request.Price,
            CompareAtPrice = request.CompareAtPrice,
            StockQuantity = request.StockQuantity,
            IsActive = request.IsActive
        };

        ValidateProduct(product);
        db.Products.Add(product);
        await db.SaveChangesAsync();
        return ToEditorDto(product);
    }

    public async Task<ProductEditorDto?> UpdateAsync(int id, UpsertProductRequest request)
    {
        var product = await db.Products.Include(x => x.Likes).SingleOrDefaultAsync(x => x.Id == id);
        if (product is null)
        {
            return null;
        }

        product.Name = request.Name.Trim();
        product.Category = request.Category.Trim();
        product.Brand = request.Brand.Trim();
        product.Size = request.Size.Trim();
        product.Color = request.Color.Trim();
        product.Description = request.Description.Trim();
        product.ImageUrl = request.ImageUrl.Trim();
        product.Price = request.Price;
        product.CompareAtPrice = request.CompareAtPrice;
        product.StockQuantity = request.StockQuantity;
        product.IsActive = request.IsActive;

        ValidateProduct(product);
        await db.SaveChangesAsync();
        return ToEditorDto(product);
    }

    private static void ValidateProduct(Product product)
    {
        if (string.IsNullOrWhiteSpace(product.Name) ||
            string.IsNullOrWhiteSpace(product.Category) ||
            string.IsNullOrWhiteSpace(product.Brand) ||
            string.IsNullOrWhiteSpace(product.Size) ||
            string.IsNullOrWhiteSpace(product.Color) ||
            string.IsNullOrWhiteSpace(product.Description) ||
            string.IsNullOrWhiteSpace(product.ImageUrl))
        {
            throw new InvalidOperationException("All product fields are required.");
        }

        if (product.Price <= 0 || product.StockQuantity < 0)
        {
            throw new InvalidOperationException("Price must be positive and stock cannot be negative.");
        }
    }

    private static ProductEditorDto ToEditorDto(Product product)
    {
        return new ProductEditorDto(
            product.Id,
            product.Name,
            product.Category,
            product.Brand,
            product.Size,
            product.Color,
            product.Description,
            product.ImageUrl,
            product.Price,
            product.CompareAtPrice,
            product.StockQuantity,
            product.IsActive,
            product.Likes.Count);
    }
}
