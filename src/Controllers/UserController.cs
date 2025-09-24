using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Contact.Models;
using Contact.Services;
using Contact.Interfaces;
using Contact.DTOs;
using System.Security.Claims;

namespace Contact.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UserController : ControllerBase
{
    private readonly UserService _userService;
    private readonly IUserProfileService _userProfileService;

    public UserController(UserService userService, IUserProfileService userProfileService)
    {
        _userService = userService;
        _userProfileService = userProfileService;
    }

    /// <summary>
    /// Get current user's cached session information
    /// </summary>
    [HttpGet("session")]
    public async Task<IActionResult> GetUserSession()
    {
        var userIdClaim = User.FindFirst("id")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out int userId))
        {
            return BadRequest(new ApiResponse<string>(null!, "Invalid user ID"));
        }

        var session = await _userService.GetUserSessionAsync(userId);
        if (session == null)
        {
            return Ok(new ApiResponse<object>(new 
            { 
                userId = userId,
                cached = false,
                message = "Session will be cached on next JWT validation"
            }, "No cached session found"));
        }

        return Ok(new ApiResponse<object>(new 
        {
            userId = session.UserId,
            username = session.Username,
            email = session.Email,
            contactId = session.ContactId,
            lastActivity = session.LastActivity,
            deviceInfo = session.DeviceInfo,
            cached = true
        }, "User session retrieved from cache"));
    }

    /// <summary>
    /// Update user activity (this will extend session cache)
    /// </summary>
    [HttpPost("activity")]
    public async Task<IActionResult> UpdateActivity([FromBody] UpdateActivityDto dto)
    {
        var userIdClaim = User.FindFirst("id")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out int userId))
        {
            return BadRequest(new ApiResponse<string>(null!, "Invalid user ID"));
        }

        await _userService.UpdateUserActivityAsync(userId, dto.DeviceInfo);
        
        return Ok(new ApiResponse<string>("Activity timestamp updated in cache", "User activity updated"));
    }

    /// <summary>
    /// Invalidate current user's session cache
    /// </summary>
    [HttpDelete("session")]
    public async Task<IActionResult> InvalidateSession()
    {
        var userIdClaim = User.FindFirst("id")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out int userId))
        {
            return BadRequest(new ApiResponse<string>(null!, "Invalid user ID"));
        }

        await _userService.InvalidateUserSessionAsync(userId);
        
        return Ok(new ApiResponse<string>("User session removed from cache", "Session cache invalidated"));
    }

    /// <summary>
    /// Get current user's profile
    /// </summary>
    [HttpGet("profile")]
    public async Task<IActionResult> GetMyProfile()
    {
        var userIdClaim = User.FindFirst("id")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out int userId))
        {
            return BadRequest(new ApiResponse<string>(null!, "Invalid user ID"));
        }

        var user = await _userProfileService.GetUserProfileByIdAsync(userId);
        if (user == null)
        {
            return NotFound(new ApiResponse<string>(null!, "User profile not found"));
        }

        var userDto = new UserProfileDto
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            PhoneNumber = user.PhoneNumber,
            Address = user.Address,
            JobTitle = user.JobTitle,
            Company = user.Company,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt,
            Carriers = user.Carriers.Select(c => new CarrierDto
            {
                Id = c.Id,
                CompanyName = c.CompanyName,
                Position = c.Position,
                Description = c.Description,
                StartDate = c.StartDate,
                EndDate = c.EndDate,
                IsCurrentJob = c.IsCurrentJob,
                DurationInDays = c.DurationInDays
            }).ToList()
        };

        return Ok(new ApiResponse<UserProfileDto>(userDto, "User profile retrieved successfully"));
    }

    /// <summary>
    /// Update current user's profile
    /// </summary>
    [HttpPut("profile")]
    public async Task<IActionResult> UpdateMyProfile([FromBody] UpdateUserProfileDto updateDto)
    {
        var userIdClaim = User.FindFirst("id")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out int userId))
        {
            return BadRequest(new ApiResponse<string>(null!, "Invalid user ID"));
        }

        var user = new User
        {
            FirstName = updateDto.FirstName,
            LastName = updateDto.LastName,
            PhoneNumber = updateDto.PhoneNumber,
            Address = updateDto.Address,
            JobTitle = updateDto.JobTitle,
            Company = updateDto.Company
        };

        var updatedUser = await _userProfileService.UpdateUserProfileAsync(userId, user);
        if (updatedUser == null)
        {
            return NotFound(new ApiResponse<string>(null!, "User profile not found"));
        }

        var userDto = new UserProfileDto
        {
            Id = updatedUser.Id,
            Username = updatedUser.Username,
            Email = updatedUser.Email,
            FirstName = updatedUser.FirstName,
            LastName = updatedUser.LastName,
            PhoneNumber = updatedUser.PhoneNumber,
            Address = updatedUser.Address,
            JobTitle = updatedUser.JobTitle,
            Company = updatedUser.Company,
            CreatedAt = updatedUser.CreatedAt,
            UpdatedAt = updatedUser.UpdatedAt
        };

        return Ok(new ApiResponse<UserProfileDto>(userDto, "User profile updated successfully"));
    }

    /// <summary>
    /// Get user profile by ID (admin only or own profile)
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetUserProfile(int id)
    {
        var currentUserIdClaim = User.FindFirst("id")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(currentUserIdClaim, out int currentUserId))
        {
            return BadRequest(new ApiResponse<string>(null!, "Invalid user ID"));
        }

        // Users can only view their own profile (you can add role-based checks here)
        if (currentUserId != id)
        {
            return Forbid();
        }

        var user = await _userProfileService.GetUserProfileByIdAsync(id);
        if (user == null)
        {
            return NotFound(new ApiResponse<string>(null!, "User profile not found"));
        }

        var userDto = new UserProfileDto
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            PhoneNumber = user.PhoneNumber,
            Address = user.Address,
            JobTitle = user.JobTitle,
            Company = user.Company,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt,
            Carriers = user.Carriers.Select(c => new CarrierDto
            {
                Id = c.Id,
                CompanyName = c.CompanyName,
                Position = c.Position,
                Description = c.Description,
                StartDate = c.StartDate,
                EndDate = c.EndDate,
                IsCurrentJob = c.IsCurrentJob,
                DurationInDays = c.DurationInDays
            }).ToList()
        };

        return Ok(new ApiResponse<UserProfileDto>(userDto, "User profile retrieved successfully"));
    }

    /// <summary>
    /// Search users (simplified - you can add role-based restrictions)
    /// </summary>
    [HttpGet("search")]
    public async Task<IActionResult> SearchUsers([FromQuery] string? q)
    {
        var users = await _userProfileService.SearchUsersAsync(q ?? "");
        
        var userDtos = users.Select(user => new UserProfileSummaryDto
        {
            Id = user.Id,
            Username = user.Username,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            JobTitle = user.JobTitle,
            Company = user.Company
        }).ToList();

        return Ok(new ApiResponse<IEnumerable<UserProfileSummaryDto>>(userDtos, "Users retrieved successfully"));
    }
}

public class UpdateActivityDto
{
    public string? DeviceInfo { get; set; }
}