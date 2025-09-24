using Contact.Middleware;

namespace Contact.Extensions;

public static class MiddlewareExtensions
{
    /// <summary>
    /// Adds the custom JWT middleware to the application pipeline.
    /// This middleware validates JWT tokens and extracts user ID for protected endpoints.
    /// </summary>
    /// <param name="app">The application builder</param>
    /// <returns>The application builder for chaining</returns>
    public static IApplicationBuilder UseJwtMiddleware(this IApplicationBuilder app)
    {
        return app.UseMiddleware<JwtMiddleware>();
    }
}

public static class HttpContextExtensions
{
    /// <summary>
    /// Gets the current user ID from the HttpContext.
    /// This is set by the JwtMiddleware after token validation.
    /// </summary>
    /// <param name="context">The HTTP context</param>
    /// <returns>User ID if available, otherwise null</returns>
    public static int? GetUserId(this HttpContext context)
    {
        if (context.Items.TryGetValue("UserId", out var userId) && userId is int id)
        {
            return id;
        }
        return null;
    }

    /// <summary>
    /// Gets the current user ID from the HttpContext.
    /// Throws exception if user ID is not available.
    /// </summary>
    /// <param name="context">The HTTP context</param>
    /// <returns>User ID</returns>
    /// <exception cref="UnauthorizedAccessException">Thrown when user ID is not available</exception>
    public static int GetRequiredUserId(this HttpContext context)
    {
        var userId = context.GetUserId();
        if (userId == null)
        {
            throw new UnauthorizedAccessException("User ID not found in context. Ensure JWT middleware is properly configured.");
        }
        return userId.Value;
    }

    /// <summary>
    /// Gets the JWT token from the HttpContext.
    /// This is set by the JwtMiddleware after token validation.
    /// </summary>
    /// <param name="context">The HTTP context</param>
    /// <returns>JWT token if available, otherwise null</returns>
    public static string? GetJwtToken(this HttpContext context)
    {
        if (context.Items.TryGetValue("Token", out var token) && token is string tokenStr)
        {
            return tokenStr;
        }
        return null;
    }
}