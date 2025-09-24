namespace Contact.Models;

public class JwtCacheEntry
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime ExpiryTime { get; set; }
    public DateTime CachedAt { get; set; } = DateTime.UtcNow;
    public string TokenHash { get; set; } = string.Empty;
}

public class UserSessionCache
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int? ContactId { get; set; }
    public DateTime LastActivity { get; set; } = DateTime.UtcNow;
    public string? DeviceInfo { get; set; }
}