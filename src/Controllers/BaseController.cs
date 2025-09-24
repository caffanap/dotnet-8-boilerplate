using Microsoft.AspNetCore.Mvc;
using Contact.Extensions;

namespace Contact.Controllers;

/// <summary>
/// Base controller that provides common functionality for all API controllers
/// </summary>
public abstract class BaseController : ControllerBase
{
    /// <summary>
    /// Gets the current authenticated user ID from the JWT token
    /// </summary>
    /// <returns>User ID from JWT token</returns>
    /// <exception cref="UnauthorizedAccessException">Thrown when user ID is not available</exception>
    protected int GetCurrentUserId()
    {
        return HttpContext.GetRequiredUserId();
    }

    /// <summary>
    /// Gets the current authenticated user ID from the JWT token
    /// Returns null if not authenticated
    /// </summary>
    /// <returns>User ID if available, otherwise null</returns>
    protected int? GetCurrentUserIdOrNull()
    {
        return HttpContext.GetUserId();
    }

    /// <summary>
    /// Gets the JWT token from the request
    /// </summary>
    /// <returns>JWT token if available, otherwise null</returns>
    protected string? GetCurrentToken()
    {
        return HttpContext.GetJwtToken();
    }

    /// <summary>
    /// Checks if the current user is the owner of the resource
    /// </summary>
    /// <param name="resourceUserId">The user ID that owns the resource</param>
    /// <returns>True if current user owns the resource</returns>
    protected bool IsCurrentUserOwner(int resourceUserId)
    {
        var currentUserId = GetCurrentUserIdOrNull();
        return currentUserId == resourceUserId;
    }

    /// <summary>
    /// Throws UnauthorizedAccessException if current user is not the owner
    /// </summary>
    /// <param name="resourceUserId">The user ID that owns the resource</param>
    /// <exception cref="UnauthorizedAccessException">Thrown when user is not the owner</exception>
    protected void EnsureCurrentUserIsOwner(int resourceUserId)
    {
        if (!IsCurrentUserOwner(resourceUserId))
        {
            throw new UnauthorizedAccessException("You can only access your own resources.");
        }
    }
}