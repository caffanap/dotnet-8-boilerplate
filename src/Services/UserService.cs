using Contact.Interfaces;
using Contact.Models;

namespace Contact.Services;

public class UserService
{
    private readonly ICacheService _cacheService;
    private readonly ILogger<UserService> _logger;

    public UserService(ICacheService cacheService, ILogger<UserService> logger)
    {
        _cacheService = cacheService;
        _logger = logger;
    }

    /// <summary>
    /// Gets cached user session data
    /// </summary>
    public async Task<UserSessionCache?> GetUserSessionAsync(int userId)
    {
        try
        {
            var cacheKey = $"user_session:{userId}";
            var session = await _cacheService.GetAsync<UserSessionCache>(cacheKey);
            
            if (session != null)
            {
                _logger.LogDebug("User session cache hit for user {UserId}", userId);
                return session;
            }

            _logger.LogDebug("User session cache miss for user {UserId}", userId);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to retrieve user session for user {UserId}", userId);
            return null;
        }
    }

    /// <summary>
    /// Updates the last activity time for a user session
    /// </summary>
    public async Task UpdateUserActivityAsync(int userId, string? deviceInfo = null)
    {
        try
        {
            var session = await GetUserSessionAsync(userId);
            if (session == null)
            {
                _logger.LogDebug("No cached session found for user {UserId} to update activity", userId);
                return;
            }

            // Update activity timestamp
            session.LastActivity = DateTime.UtcNow;
            if (!string.IsNullOrEmpty(deviceInfo))
            {
                session.DeviceInfo = deviceInfo;
            }

            // Re-cache with updated activity
            var cacheKey = $"user_session:{userId}";
            
            // Get remaining TTL to preserve original expiry
            // For simplicity, we'll extend by 15 minutes from last activity
            var extendedExpiry = TimeSpan.FromMinutes(15);
            await _cacheService.SetAsync(cacheKey, session, extendedExpiry);
            
            _logger.LogDebug("Updated activity for user {UserId}", userId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to update user activity for user {UserId}", userId);
        }
    }

    /// <summary>
    /// Invalidates a user's cached session data
    /// </summary>
    public async Task InvalidateUserSessionAsync(int userId)
    {
        try
        {
            var cacheKey = $"user_session:{userId}";
            await _cacheService.RemoveAsync(cacheKey);
            _logger.LogDebug("Invalidated user session for user {UserId}", userId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to invalidate user session for user {UserId}", userId);
        }
    }
}