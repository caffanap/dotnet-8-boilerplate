using Microsoft.EntityFrameworkCore;
using Contact.Data;
using Contact.Interfaces;
using Contact.Models;

namespace Contact.Services;

public class UserProfileService : IUserProfileService
{
    private readonly ApplicationDbContext _context;
    private readonly ICacheService _cacheService;
    private readonly ILogger<UserProfileService> _logger;

    public UserProfileService(ApplicationDbContext context, ICacheService cacheService, ILogger<UserProfileService> logger)
    {
        _context = context;
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task<User?> GetUserProfileByIdAsync(int userId)
    {
        try
        {
            // Try cache first
            var cacheKey = $"user_profile:{userId}";
            var cachedUser = await _cacheService.GetAsync<User>(cacheKey);
            
            if (cachedUser != null)
            {
                _logger.LogDebug("User profile cache hit for user {UserId}", userId);
                return cachedUser;
            }

            // Get from database
            var user = await _context.Users
                .Include(u => u.Carriers)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user != null)
            {
                // Cache for 15 minutes
                await _cacheService.SetAsync(cacheKey, user, TimeSpan.FromMinutes(15));
                _logger.LogDebug("User profile cached for user {UserId}", userId);
            }

            return user;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to get user profile for user {UserId}", userId);
            // Fallback to database only
            return await _context.Users
                .Include(u => u.Carriers)
                .FirstOrDefaultAsync(u => u.Id == userId);
        }
    }

    public async Task<User?> UpdateUserProfileAsync(int userId, User updatedUser)
    {
        try
        {
            var existingUser = await _context.Users.FindAsync(userId);
            
            if (existingUser == null)
            {
                return null;
            }

            // Update profile fields
            existingUser.FirstName = updatedUser.FirstName;
            existingUser.LastName = updatedUser.LastName;
            existingUser.PhoneNumber = updatedUser.PhoneNumber;
            existingUser.Address = updatedUser.Address;
            existingUser.JobTitle = updatedUser.JobTitle;
            existingUser.Company = updatedUser.Company;
            existingUser.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            // Invalidate cache
            var cacheKey = $"user_profile:{userId}";
            await _cacheService.RemoveAsync(cacheKey);
            _logger.LogDebug("User profile cache invalidated for user {UserId}", userId);

            return existingUser;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update user profile for user {UserId}", userId);
            return null;
        }
    }

    public async Task<bool> UserProfileExistsAsync(int userId)
    {
        return await _context.Users.AnyAsync(u => u.Id == userId);
    }

    public async Task<IEnumerable<User>> GetAllUsersAsync()
    {
        try
        {
            var cacheKey = "all_users";
            var cachedUsers = await _cacheService.GetAsync<IEnumerable<User>>(cacheKey);
            
            if (cachedUsers != null)
            {
                _logger.LogDebug("All users cache hit");
                return cachedUsers;
            }

            var users = await _context.Users
                .Include(u => u.Carriers)
                .ToListAsync();

            // Cache for 5 minutes
            await _cacheService.SetAsync(cacheKey, users, TimeSpan.FromMinutes(5));
            _logger.LogDebug("All users cached");

            return users;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to get all users from cache");
            return await _context.Users
                .Include(u => u.Carriers)
                .ToListAsync();
        }
    }

    public async Task<IEnumerable<User>> SearchUsersAsync(string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return await GetAllUsersAsync();
        }

        var normalizedTerm = searchTerm.ToLower().Trim();
        
        return await _context.Users
            .Include(u => u.Carriers)
            .Where(u => u.FirstName.ToLower().Contains(normalizedTerm) ||
                       u.LastName.ToLower().Contains(normalizedTerm) ||
                       u.Username.ToLower().Contains(normalizedTerm) ||
                       u.Email.ToLower().Contains(normalizedTerm) ||
                       (u.Company != null && u.Company.ToLower().Contains(normalizedTerm)) ||
                       (u.JobTitle != null && u.JobTitle.ToLower().Contains(normalizedTerm)))
            .ToListAsync();
    }

    /// <summary>
    /// Invalidates user profile cache
    /// </summary>
    public async Task InvalidateUserProfileCacheAsync(int userId)
    {
        try
        {
            var cacheKey = $"user_profile:{userId}";
            await _cacheService.RemoveAsync(cacheKey);
            
            // Also invalidate all users cache since it might contain this user
            await _cacheService.RemoveAsync("all_users");
            
            _logger.LogDebug("User profile cache invalidated for user {UserId}", userId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to invalidate user profile cache for user {UserId}", userId);
        }
    }
}