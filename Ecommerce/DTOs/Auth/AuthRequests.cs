using System.ComponentModel.DataAnnotations;

namespace Ecommerce.DTOs.Auth;

public sealed record RegisterRequest(
    [Required, MaxLength(120)] string FullName,
    [Required, EmailAddress, MaxLength(160)] string Email,
    [Required, MinLength(8), MaxLength(100)] string Password);

public sealed record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);

public sealed record AuthResponse(string Token, DateTime ExpiresUtc, UserProfileDto User);

public sealed record UserProfileDto(int Id, string FullName, string Email, string Role);

public sealed record UpdateProfileRequest(string FullName, string Email, string? Password);