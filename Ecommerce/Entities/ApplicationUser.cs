using System.ComponentModel.DataAnnotations;

namespace Ecommerce.Entities;

public sealed class ApplicationUser
{
    public int Id { get; set; }

    [MaxLength(120)]
    public required string FullName { get; set; }

    [MaxLength(160)]
    public required string Email { get; set; }

    public required string PasswordHash { get; set; }

    [MaxLength(40)]
    public string Role { get; set; } = "Customer";

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public ICollection<CartItem> CartItems { get; set; } = [];
    public ICollection<ProductLike> Likes { get; set; } = [];
}
