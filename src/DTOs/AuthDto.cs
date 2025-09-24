using System.ComponentModel.DataAnnotations;

namespace Contact.DTOs;

public record LoginDto(
    [Required]
    [EmailAddress]
    string Email,
    
    [Required]
    [MinLength(6)]
    string Password
);

public record RegisterDto(
    [Required]
    [StringLength(50)]
    string Username,
    
    [Required]
    [EmailAddress]
    [StringLength(255)]
    string Email,
    
    [Required]
    [MinLength(6)]
    [StringLength(100)]
    string Password,
    
    [StringLength(100)]
    string? FirstName = null,
    
    [StringLength(100)]
    string? LastName = null
);

public record AuthResponseDto(
    string Token,
    string RefreshToken,
    DateTime ExpiresAt,
    UserDto User
);

public record UserDto(
    int Id,
    string Username,
    string Email,
    string? FirstName,
    string? LastName,
    DateTime CreatedAt
);

public record RefreshTokenDto(
    [Required]
    string RefreshToken
);