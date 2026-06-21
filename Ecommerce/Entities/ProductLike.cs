namespace Ecommerce.Entities;

public sealed class ProductLike
{
    public int UserId { get; set; }
    public int ProductId { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public ApplicationUser User { get; set; } = null!;
    public Product Product { get; set; } = null!;
}
