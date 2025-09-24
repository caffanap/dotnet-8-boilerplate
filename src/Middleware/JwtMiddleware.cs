using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Security.Cryptography;
using Contact.Interfaces;
using Contact.Models;

namespace Contact.Middleware;

public class JwtMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<JwtMiddleware> _logger;
    private readonly TokenValidationParameters _tokenValidationParameters;

    public JwtMiddleware(RequestDelegate next, IConfiguration configuration, ILogger<JwtMiddleware> logger)
    {
        _next = next;
        _logger = logger;
        
        var key = Encoding.ASCII.GetBytes(configuration["Jwt:SecretKey"] ?? throw new InvalidOperationException("JWT SecretKey not configured"));
        _tokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(key),
            ValidateIssuer = true,
            ValidIssuer = configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = configuration["Jwt:Audience"],
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value?.ToLower();
        
        // Skip JWT validation for public endpoints
        var publicPaths = new[]
        {
            "/api/auth/login",
            "/api/auth/register",
            "/api/test/public",
            "/api/public",
            "/health",
            "/swagger"
        };

        if (publicPaths.Any(p => path?.StartsWith(p) == true))
        {
            await _next(context);
            return;
        }

        var token = ExtractTokenFromHeader(context);
        
        if (string.IsNullOrEmpty(token))
        {
            _logger.LogWarning("No JWT token found in request to {Path}", path);
            await WriteUnauthorizedResponse(context, "Access token is required");
            return;
        }

        try
        {
            // Get cache service from the request scope
            var cacheService = context.RequestServices.GetRequiredService<ICacheService>();
            var userId = await ValidateTokenAndExtractUserIdAsync(token, cacheService);
            
            if (userId == null)
            {
                _logger.LogWarning("Invalid JWT token in request to {Path}", path);
                await WriteUnauthorizedResponse(context, "Invalid access token");
                return;
            }

            // Add user ID to HttpContext for use in controllers
            context.Items["UserId"] = userId.Value;
            context.Items["Token"] = token;
            
            _logger.LogInformation("User {UserId} authenticated for {Path}", userId, path);
            
            await _next(context);
        }
        catch (SecurityTokenExpiredException)
        {
            _logger.LogWarning("Expired JWT token in request to {Path}", path);
            await WriteUnauthorizedResponse(context, "Token has expired");
        }
        catch (SecurityTokenException ex)
        {
            _logger.LogWarning("Invalid JWT token in request to {Path}: {Error}", path, ex.Message);
            await WriteUnauthorizedResponse(context, "Invalid token format");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating JWT token in request to {Path}", path);
            await WriteUnauthorizedResponse(context, "Token validation failed");
        }
    }

    private string? ExtractTokenFromHeader(HttpContext context)
    {
        var authHeader = context.Request.Headers["Authorization"].FirstOrDefault();
        
        if (string.IsNullOrEmpty(authHeader))
            return null;

        if (authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return authHeader.Substring("Bearer ".Length).Trim();
        }

        return null;
    }

    private async Task<int?> ValidateTokenAndExtractUserIdAsync(string token, ICacheService cacheService)
    {
        try
        {
            // Generate cache key from token hash
            var tokenHash = ComputeTokenHash(token);
            var cacheKey = $"jwt:token:{tokenHash}";
            
            // Try to get from cache first
            var cachedEntry = await cacheService.GetAsync<JwtCacheEntry>(cacheKey);
            if (cachedEntry != null)
            {
                // Check if cached token is still valid
                if (cachedEntry.ExpiryTime > DateTime.UtcNow)
                {
                    _logger.LogDebug("JWT validation cache hit for user {UserId}", cachedEntry.UserId);
                    return cachedEntry.UserId;
                }
                else
                {
                    // Remove expired token from cache
                    await cacheService.RemoveAsync(cacheKey);
                    _logger.LogDebug("Removed expired JWT from cache for user {UserId}", cachedEntry.UserId);
                }
            }

            // If not in cache or expired, validate token normally
            var tokenHandler = new JwtSecurityTokenHandler();
            
            var principal = tokenHandler.ValidateToken(token, _tokenValidationParameters, out var validatedToken);
            
            // Debug: Log all claims to help troubleshoot
            _logger.LogDebug("JWT Claims found: {Claims}", 
                string.Join(", ", principal.Claims.Select(c => $"{c.Type}:{c.Value}")));
            
            // Extract user ID from claims
            var userIdClaim = principal.FindFirst("userId") ?? // Custom claim
                             principal.FindFirst("nameid") ?? // .NET default name identifier  
                             principal.FindFirst("sub") ?? // Standard JWT claim
                             principal.FindFirst(ClaimTypes.NameIdentifier); // .NET claim
            
            if (userIdClaim != null && int.TryParse(userIdClaim.Value, out var userId))
            {
                _logger.LogDebug("Successfully extracted userId {UserId} from claim {ClaimType}", 
                    userId, userIdClaim.Type);

                // Cache the validated token for future requests
                var jwtSecurityToken = validatedToken as JwtSecurityToken;
                var cacheEntry = new JwtCacheEntry
                {
                    UserId = userId,
                    Username = principal.FindFirst("unique_name")?.Value ?? principal.FindFirst("username")?.Value ?? "",
                    Email = principal.FindFirst("email")?.Value ?? "",
                    ExpiryTime = jwtSecurityToken?.ValidTo ?? DateTime.UtcNow.AddMinutes(1),
                    TokenHash = tokenHash
                };

                // Cache until token expires
                var cacheExpiry = cacheEntry.ExpiryTime - DateTime.UtcNow;
                if (cacheExpiry > TimeSpan.Zero)
                {
                    await cacheService.SetAsync(cacheKey, cacheEntry, cacheExpiry);
                    _logger.LogDebug("JWT cached for user {UserId} until {ExpiryTime}", userId, cacheEntry.ExpiryTime);
                }

                // Also cache user session data
                await CacheUserSessionAsync(userId, cacheEntry.Username, cacheEntry.Email, cacheExpiry, cacheService);

                return userId;
            }

            _logger.LogWarning("Could not extract userId from any known claim types");
            return null;
        }
        catch (SecurityTokenExpiredException ex)
        {
            _logger.LogWarning("Expired JWT token: {Error}", ex.Message);
            throw;
        }
        catch (SecurityTokenException ex)
        {
            _logger.LogWarning("Invalid JWT token: {Error}", ex.Message);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating JWT token");
            throw;
        }
    }

    private static string ComputeTokenHash(string token)
    {
        using var sha256 = SHA256.Create();
        var hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(hashBytes)[..16]; // First 16 characters
    }

    private async Task CacheUserSessionAsync(int userId, string username, string email, TimeSpan cacheExpiry, ICacheService cacheService)
    {
        try
        {
            if (cacheExpiry <= TimeSpan.Zero) return;

            var sessionCacheKey = $"user_session:{userId}";
            var sessionData = new UserSessionCache
            {
                UserId = userId,
                Username = username,
                Email = email,
                LastActivity = DateTime.UtcNow
            };

            await cacheService.SetAsync(sessionCacheKey, sessionData, cacheExpiry);
            _logger.LogDebug("User session cached for user {UserId} with key {CacheKey}", userId, sessionCacheKey);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to cache user session for user {UserId}", userId);
        }
    }

    private async Task WriteUnauthorizedResponse(HttpContext context, string message)
    {
        context.Response.StatusCode = 401;
        context.Response.ContentType = "application/json";
        
        var response = new
        {
            message = message,
            statusCode = 401,
            timestamp = DateTime.UtcNow
        };

        var jsonResponse = System.Text.Json.JsonSerializer.Serialize(response);
        await context.Response.WriteAsync(jsonResponse);
    }
}