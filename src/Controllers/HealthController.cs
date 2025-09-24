using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;
using Contact.Data;

namespace Contact.Controllers;

[ApiController]
[Route("[controller]")]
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
        var healthStatus = new
        {
            status = "healthy",
            timestamp = DateTime.UtcNow,
            version = "1.0.0",
            environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Unknown",
            uptime = TimeSpan.FromMilliseconds(Environment.TickCount64).ToString(),
            checks = new
            {
                database = await CheckDatabaseHealth(),
                redis = await CheckRedisHealth(),
                memory = CheckMemoryHealth()
            }
        };

        var overallHealthy = healthStatus.checks.database.healthy && 
                           healthStatus.checks.redis.healthy && 
                           healthStatus.checks.memory.healthy;

        return overallHealthy ? Ok(healthStatus) : StatusCode(503, healthStatus);
    }

    private async Task<object> CheckDatabaseHealth()
    {
        try
        {
            var canConnect = await _context.Database.CanConnectAsync();
            var responseTime = await MeasureResponseTime(async () => await _context.Users.CountAsync());
            
            return new
            {
                healthy = canConnect,
                responseTimeMs = responseTime,
                message = canConnect ? "Database connection successful" : "Database connection failed"
            };
        }
        catch (Exception ex)
        {
            return new
            {
                healthy = false,
                responseTimeMs = -1,
                message = $"Database error: {ex.Message}"
            };
        }
    }

    private async Task<object> CheckRedisHealth()
    {
        try
        {
            var database = _redis.GetDatabase();
            var responseTime = await MeasureResponseTime(async () => await database.PingAsync());
            
            return new
            {
                healthy = true,
                responseTimeMs = responseTime,
                message = "Redis connection successful"
            };
        }
        catch (Exception ex)
        {
            return new
            {
                healthy = false,
                responseTimeMs = -1,
                message = $"Redis error: {ex.Message}"
            };
        }
    }

    private object CheckMemoryHealth()
    {
        try
        {
            var process = System.Diagnostics.Process.GetCurrentProcess();
            var workingSetMB = process.WorkingSet64 / 1024 / 1024;
            var isHealthy = workingSetMB < 500; // Alert if over 500MB
            
            return new
            {
                healthy = isHealthy,
                workingSetMB = workingSetMB,
                message = isHealthy ? "Memory usage normal" : "High memory usage detected"
            };
        }
        catch (Exception ex)
        {
            return new
            {
                healthy = false,
                workingSetMB = -1,
                message = $"Memory check error: {ex.Message}"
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