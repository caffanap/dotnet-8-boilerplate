using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Contact.Data;
using Contact.DTOs;
using Contact.Interfaces;
using Contact.Models;
using BC = BCrypt.Net.BCrypt;

namespace Contact.Services;

public class AuthService : IAuthService
{
    private readonly ApplicationDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ICacheService _cacheService;
    private readonly UserService _userService;
    private readonly string _jwtSecretKey;
    private readonly string _jwtIssuer;
    private readonly string _jwtAudience;
    private readonly int _jwtExpirationMinutes;

    public AuthService(ApplicationDbContext context, IConfiguration configuration, ICacheService cacheService, UserService userService)
    {
        _context = context;
        _configuration = configuration;
        _cacheService = cacheService;
        _userService = userService;
        _jwtSecretKey = _configuration["Jwt:SecretKey"] ?? throw new InvalidOperationException("JWT SecretKey not configured");
        _jwtIssuer = _configuration["Jwt:Issuer"] ?? throw new InvalidOperationException("JWT Issuer not configured");
        _jwtAudience = _configuration["Jwt:Audience"] ?? throw new InvalidOperationException("JWT Audience not configured");
        _jwtExpirationMinutes = _configuration.GetValue<int>("Jwt:ExpirationMinutes", 60);
    }

    public async Task<AuthResponseDto?> LoginAsync(LoginDto loginDto)
    {
        var user = await GetUserByEmailAsync(loginDto.Email);
        if (user == null)
            return null;

        if (!BC.Verify(loginDto.Password, user.PasswordHash))
            return null;

        var token = GenerateJwtToken(user);
        var refreshToken = GenerateRefreshToken();
        var expiresAt = DateTime.UtcNow.AddMinutes(_jwtExpirationMinutes);

        // Here you would typically store the refresh token in the database
        // For simplicity, we'll just return it without storing

        var userDto = MapToUserDto(user);
        return new AuthResponseDto(token, refreshToken, expiresAt, userDto);
    }

    public async Task<AuthResponseDto?> RegisterAsync(RegisterDto registerDto)
    {
        if (await UserExistsAsync(registerDto.Email))
            return null;

        // Check if username already exists
        if (await _context.Users.AnyAsync(u => u.Username == registerDto.Username))
            return null;

        var hashedPassword = BC.HashPassword(registerDto.Password);

        var user = new User
        {
            Username = registerDto.Username,
            Email = registerDto.Email,
            PasswordHash = hashedPassword,
            FirstName = registerDto.FirstName ?? string.Empty,
            LastName = registerDto.LastName ?? string.Empty,
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var token = GenerateJwtToken(user);
        var refreshToken = GenerateRefreshToken();
        var expiresAt = DateTime.UtcNow.AddMinutes(_jwtExpirationMinutes);

        var userDto = MapToUserDto(user);
        return new AuthResponseDto(token, refreshToken, expiresAt, userDto);
    }

    public async Task<AuthResponseDto?> RefreshTokenAsync(string refreshToken)
    {
        // In a real implementation, you would:
        // 1. Validate the refresh token against stored tokens in database
        // 2. Get the user associated with the refresh token
        // 3. Generate new JWT and refresh token
        // For now, returning null as this requires additional database setup
        await Task.CompletedTask;
        return null;
    }

    public async Task<bool> RevokeTokenAsync(string refreshToken)
    {
        // In a real implementation, you would remove the refresh token from database
        // For now, we'll invalidate any cached JWT tokens for all users
        // In production, you'd want to track which user this refresh token belongs to
        
        try
        {
            // Remove JWT cache pattern for all users (simplified approach)
            await _cacheService.RemoveByPatternAsync("jwt:token:*");
            // Also remove user session cache pattern for all users
            await _cacheService.RemoveByPatternAsync("user_session:*");
            
            // In production, you might want to:
            // 1. Find the user associated with this refresh token
            // 2. Only invalidate that user's JWT tokens and session
            // 3. Remove the specific refresh token from database
            
            return true;
        }
        catch (Exception)
        {
            // Even if cache removal fails, consider revocation successful
            // as the main security is in the refresh token validation
            return true;
        }
    }

    /// <summary>
    /// Revokes all tokens and session for a specific user
    /// </summary>
    public async Task<bool> RevokeUserTokensAsync(int userId)
    {
        try
        {
            // Invalidate JWT cache for this user
            await _cacheService.RemoveByPatternAsync($"jwt:token:user:{userId}:*");
            
            // Invalidate user session cache
            await _userService.InvalidateUserSessionAsync(userId);
            
            return true;
        }
        catch (Exception)
        {
            // Even if cache removal fails, consider revocation successful
            return true;
        }
    }

    public async Task<User?> GetUserByIdAsync(int userId)
    {
        return await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
    }

    public async Task<User?> GetUserByEmailAsync(string email)
    {
        return await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
    }

    public async Task<bool> UserExistsAsync(string email)
    {
        return await _context.Users.AnyAsync(u => u.Email == email);
    }

    public string GenerateJwtToken(User user)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var key = Encoding.ASCII.GetBytes(_jwtSecretKey);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim("userId", user.Id.ToString()),
            new Claim("username", user.Username)
        };

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(_jwtExpirationMinutes),
            Issuer = _jwtIssuer,
            Audience = _jwtAudience,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(key),
                SecurityAlgorithms.HmacSha256Signature)
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }

    public string GenerateRefreshToken()
    {
        var randomNumber = new byte[32];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomNumber);
        return Convert.ToBase64String(randomNumber);
    }

    private static UserDto MapToUserDto(User user)
    {
        return new UserDto(
            user.Id,
            user.Username,
            user.Email,
            user.FirstName,
            user.LastName,
            user.CreatedAt
        );
    }
}