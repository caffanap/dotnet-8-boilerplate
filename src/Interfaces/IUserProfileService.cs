using Contact.Models;

namespace Contact.Interfaces;

public interface IUserProfileService
{
    Task<User?> GetUserProfileByIdAsync(int userId);
    Task<User?> UpdateUserProfileAsync(int userId, User user);
    Task<bool> UserProfileExistsAsync(int userId);
    Task<IEnumerable<User>> GetAllUsersAsync();
    Task<IEnumerable<User>> SearchUsersAsync(string searchTerm);
}