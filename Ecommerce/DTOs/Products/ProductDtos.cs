namespace Ecommerce.DTOs.Products;

public sealed record ProductListItemDto(
    int Id,
    string Name,
    string Category,
    string Brand,
    string Size,
    string Color,
    string ImageUrl,
    decimal Price,
    decimal? CompareAtPrice,
    int StockQuantity,
    int LikeCount,
    bool IsLiked);

public sealed record ProductDetailsDto(
    int Id,
    string Name,
    string Category,
    string Brand,
    string Size,
    string Color,
    string Description,
    string ImageUrl,
    decimal Price,
    decimal? CompareAtPrice,
    int StockQuantity,
    int LikeCount,
    bool IsLiked);

public sealed record ProductEditorDto(
    int Id,
    string Name,
    string Category,
    string Brand,
    string Size,
    string Color,
    string Description,
    string ImageUrl,
    decimal Price,
    decimal? CompareAtPrice,
    int StockQuantity,
    bool IsActive,
    int LikeCount);

public sealed record UpsertProductRequest(
    string Name,
    string Category,
    string Brand,
    string Size,
    string Color,
    string Description,
    string ImageUrl,
    decimal Price,
    decimal? CompareAtPrice,
    int StockQuantity,
    bool IsActive);
