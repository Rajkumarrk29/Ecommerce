using System.ComponentModel.DataAnnotations;

namespace Ecommerce.Entities;

public sealed class Product
{
    public int Id { get; set; }

    [MaxLength(140)]
    public required string Name { get; set; }

    [MaxLength(80)]
    public required string Category { get; set; }

    [MaxLength(120)]
    public required string Brand { get; set; }

    [MaxLength(40)]
    public required string Size { get; set; }

    [MaxLength(40)]
    public required string Color { get; set; }

    public required string Description { get; set; }
    public required string ImageUrl { get; set; }
    public decimal Price { get; set; }
    public decimal? CompareAtPrice { get; set; }
    public int StockQuantity { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public ICollection<CartItem> CartItems { get; set; } = [];
    public ICollection<ProductLike> Likes { get; set; } = [];
}
