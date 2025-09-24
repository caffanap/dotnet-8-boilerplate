using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Contact.DTOs;

namespace Contact.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TestController : BaseController
{
    [HttpGet("public")]
    [AllowAnonymous]
    public IActionResult PublicEndpoint()
    {
        return Ok(ApiResponse.Success(new { message = "This is a public endpoint" }, "Public access successful"));
    }

    [HttpGet("protected")]
    [Authorize]
    public IActionResult ProtectedEndpoint()
    {
        var userId = GetCurrentUserId();
        var token = GetCurrentToken();
        
        var responseData = new
        {
            message = "This is a protected endpoint",
            userId = userId,
            tokenPreview = token?.Substring(0, Math.Min(20, token.Length)) + "...",
            timestamp = DateTime.UtcNow
        };

        return Ok(ApiResponse.Success(responseData, $"Protected access successful for user {userId}"));
    }

    [HttpGet("user-info")]
    [Authorize]
    public IActionResult GetUserInfo()
    {
        try
        {
            var userId = GetCurrentUserId();
            var userIdOrNull = GetCurrentUserIdOrNull();
            
            var responseData = new
            {
                userId = userId,
                userIdOrNull = userIdOrNull,
                isAuthenticated = true,
                timestamp = DateTime.UtcNow,
                claims = User.Claims.Select(c => new { c.Type, c.Value }).ToList()
            };

            return Ok(ApiResponse.Success(responseData, "User info retrieved successfully"));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(ApiResponse.Error(ex.Message));
        }
    }

    [HttpGet("owner-check/{resourceUserId}")]
    [Authorize]
    public IActionResult CheckOwnership(int resourceUserId)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            var isOwner = IsCurrentUserOwner(resourceUserId);
            
            var responseData = new
            {
                currentUserId = currentUserId,
                resourceUserId = resourceUserId,
                isOwner = isOwner,
                message = isOwner ? "You own this resource" : "You don't own this resource"
            };

            return Ok(ApiResponse.Success(responseData, "Ownership check completed"));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(ApiResponse.Error(ex.Message));
        }
    }

    [HttpPost("owner-required/{resourceUserId}")]
    [Authorize]
    public IActionResult RequireOwnership(int resourceUserId)
    {
        try
        {
            EnsureCurrentUserIsOwner(resourceUserId);
            
            var responseData = new
            {
                message = "Access granted - you own this resource",
                currentUserId = GetCurrentUserId(),
                resourceUserId = resourceUserId
            };

            return Ok(ApiResponse.Success(responseData, "Owner access successful"));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
    }

    [HttpPost("validation-test")]
    [AllowAnonymous]
    public IActionResult ValidationTest(TestValidationDto dto)
    {
        // This endpoint will automatically validate the DTO thanks to FluentValidation
        return Ok(ApiResponse.Success(dto, "Validation passed successfully"));
    }
}

// Test DTO for validation demonstration
public class TestValidationDto
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int Age { get; set; }
    public string? Phone { get; set; }
}