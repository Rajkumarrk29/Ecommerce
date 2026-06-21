namespace Ecommerce.DTOs.Cart;

public sealed record AddCartItemRequest(int ProductId, int Quantity);

public sealed record CartItemDto(
    int Id,
    int ProductId,
    string ProductName,
    string ImageUrl,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal);

public sealed record CartSummaryDto(IReadOnlyList<CartItemDto> Items, int TotalItems, decimal Subtotal);
