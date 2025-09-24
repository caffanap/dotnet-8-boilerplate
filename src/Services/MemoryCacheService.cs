using Microsoft.Extensions.Caching.Memory;
using Contact.Interfaces;
using System.Text.Json;

namespace Contact.Services;

public class MemoryCacheService : ICacheService
{
    private readonly IMemoryCache _memoryCache;
    private readonly ILogger<MemoryCacheService> _logger;
    private readonly JsonSerializerOptions _jsonOptions;

    public MemoryCacheService(IMemoryCache memoryCache, ILogger<MemoryCacheService> logger)
    {
        _memoryCache = memoryCache;
        _logger = logger;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };
    }

    public Task<T?> GetAsync<T>(string key) where T : class
    {
        try
        {
            var result = _memoryCache.Get<T>(key);
            if (result != null)
            {
                _logger.LogDebug("Memory cache hit for key: {Key}", key);
            }
            else
            {
                _logger.LogDebug("Memory cache miss for key: {Key}", key);
            }
            return Task.FromResult(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting memory cache for key: {Key}", key);
            return Task.FromResult<T?>(null);
        }
    }

    public Task<string?> GetStringAsync(string key)
    {
        try
        {
            var result = _memoryCache.Get<string>(key);
            return Task.FromResult(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting string memory cache for key: {Key}", key);
            return Task.FromResult<string?>(null);
        }
    }

    public Task SetAsync<T>(string key, T value, TimeSpan? expiry = null) where T : class
    {
        try
        {
            var options = new MemoryCacheEntryOptions();
            if (expiry.HasValue)
            {
                options.AbsoluteExpirationRelativeToNow = expiry;
            }

            _memoryCache.Set(key, value, options);
            _logger.LogDebug("Memory cache set for key: {Key}, expiry: {Expiry}", key, expiry);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting memory cache for key: {Key}", key);
        }
        
        return Task.CompletedTask;
    }

    public Task SetStringAsync(string key, string value, TimeSpan? expiry = null)
    {
        try
        {
            var options = new MemoryCacheEntryOptions();
            if (expiry.HasValue)
            {
                options.AbsoluteExpirationRelativeToNow = expiry;
            }

            _memoryCache.Set(key, value, options);
            _logger.LogDebug("Memory cache set for string key: {Key}, expiry: {Expiry}", key, expiry);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting string memory cache for key: {Key}", key);
        }
        
        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key)
    {
        try
        {
            _memoryCache.Remove(key);
            _logger.LogDebug("Memory cache removed for key: {Key}", key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing memory cache for key: {Key}", key);
        }
        
        return Task.CompletedTask;
    }

    public Task RemoveByPatternAsync(string pattern)
    {
        // Memory cache doesn't support pattern removal easily
        _logger.LogWarning("Pattern removal not efficiently supported in memory cache for pattern: {Pattern}", pattern);
        return Task.CompletedTask;
    }

    public Task<bool> ExistsAsync(string key)
    {
        try
        {
            var exists = _memoryCache.TryGetValue(key, out _);
            return Task.FromResult(exists);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking memory cache existence for key: {Key}", key);
            return Task.FromResult(false);
        }
    }

    public Task<long> IncrementAsync(string key, long value = 1, TimeSpan? expiry = null)
    {
        try
        {
            var current = _memoryCache.Get<long?>(key) ?? 0;
            var newValue = current + value;
            
            var options = new MemoryCacheEntryOptions();
            if (expiry.HasValue)
            {
                options.AbsoluteExpirationRelativeToNow = expiry;
            }
            
            _memoryCache.Set(key, newValue, options);
            return Task.FromResult(newValue);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error incrementing memory cache for key: {Key}", key);
            return Task.FromResult(0L);
        }
    }

    public Task<long> DecrementAsync(string key, long value = 1, TimeSpan? expiry = null)
    {
        try
        {
            var current = _memoryCache.Get<long?>(key) ?? 0;
            var newValue = Math.Max(0, current - value);
            
            var options = new MemoryCacheEntryOptions();
            if (expiry.HasValue)
            {
                options.AbsoluteExpirationRelativeToNow = expiry;
            }
            
            _memoryCache.Set(key, newValue, options);
            return Task.FromResult(newValue);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error decrementing memory cache for key: {Key}", key);
            return Task.FromResult(0L);
        }
    }
}