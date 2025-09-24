using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;
using Contact.Data;

namespace Contact.Controllers;

public class HealthCheck
{
    public bool Healthy { get; set; }
    public long ResponseTimeMs { get; set; }
    public string Message { get; set; } = string.Empty;
    public long? WorkingSetMB { get; set; }
}

public class HealthStatus
{
    public string Status { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string Version { get; set; } = string.Empty;
    public string Environment { get; set; } = string.Empty;
    public string Uptime { get; set; } = string.Empty;
    public HealthChecks Checks { get; set; } = new();
}

public class HealthChecks
{
    public HealthCheck Database { get; set; } = new();
    public HealthCheck Redis { get; set; } = new();
    public HealthCheck Memory { get; set; } = new();
}

[ApiController]
[Route("health")]
public class HealthController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IConnectionMultiplexer _redis;

    public HealthController(ApplicationDbContext context, IConnectionMultiplexer redis)
    {
        _context = context;
        _redis = redis;
    }

    /// <summary>
    /// Basic health check endpoint
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var healthStatus = new HealthStatus
        {
            Status = "healthy",
            Timestamp = DateTime.UtcNow,
            Version = "1.0.0",
            Environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Unknown",
            Uptime = TimeSpan.FromMilliseconds(Environment.TickCount64).ToString(),
            Checks = new HealthChecks
            {
                Database = await CheckDatabaseHealth(),
                Redis = await CheckRedisHealth(),
                Memory = CheckMemoryHealth()
            }
        };

        var overallHealthy = healthStatus.Checks.Database.Healthy && 
                           healthStatus.Checks.Redis.Healthy && 
                           healthStatus.Checks.Memory.Healthy;

        healthStatus.Status = overallHealthy ? "healthy" : "unhealthy";

        return overallHealthy ? Ok(healthStatus) : StatusCode(503, healthStatus);
    }

    private async Task<HealthCheck> CheckDatabaseHealth()
    {
        try
        {
            var canConnect = await _context.Database.CanConnectAsync();
            var responseTime = await MeasureResponseTime(async () => await _context.Users.CountAsync());
            
            return new HealthCheck
            {
                Healthy = canConnect,
                ResponseTimeMs = responseTime,
                Message = canConnect ? "Database connection successful" : "Database connection failed"
            };
        }
        catch (Exception ex)
        {
            return new HealthCheck
            {
                Healthy = false,
                ResponseTimeMs = -1,
                Message = $"Database error: {ex.Message}"
            };
        }
    }

    private async Task<HealthCheck> CheckRedisHealth()
    {
        try
        {
            var database = _redis.GetDatabase();
            var responseTime = await MeasureResponseTime(async () => await database.PingAsync());
            
            return new HealthCheck
            {
                Healthy = true,
                ResponseTimeMs = responseTime,
                Message = "Redis connection successful"
            };
        }
        catch (Exception ex)
        {
            return new HealthCheck
            {
                Healthy = false,
                ResponseTimeMs = -1,
                Message = $"Redis error: {ex.Message}"
            };
        }
    }

    private HealthCheck CheckMemoryHealth()
    {
        try
        {
            var process = System.Diagnostics.Process.GetCurrentProcess();
            var workingSetMB = process.WorkingSet64 / 1024 / 1024;
            var isHealthy = workingSetMB < 500; // Alert if over 500MB
            
            return new HealthCheck
            {
                Healthy = isHealthy,
                WorkingSetMB = workingSetMB,
                Message = isHealthy ? "Memory usage normal" : "High memory usage detected"
            };
        }
        catch (Exception ex)
        {
            return new HealthCheck
            {
                Healthy = false,
                WorkingSetMB = -1,
                Message = $"Memory check error: {ex.Message}"
            };
        }
    }

    private async Task<long> MeasureResponseTime(Func<Task> action)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        await action();
        stopwatch.Stop();
        return stopwatch.ElapsedMilliseconds;
    }
}