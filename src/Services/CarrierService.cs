using Microsoft.EntityFrameworkCore;
using Contact.Data;
using Contact.Interfaces;
using Contact.DTOs;
using Contact.Models;

namespace Contact.Services;

public class CarrierService : ICarrierService
{
    private readonly ApplicationDbContext _context;

    public CarrierService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<CarrierResponseDto>> GetAllCarriersAsync()
    {
        var carriers = await _context.Carriers
            .Include(c => c.User)
            .OrderByDescending(c => c.StartDate)
            .ToListAsync();

        return carriers.Select(MapToResponseDto);
    }

    public async Task<IEnumerable<CarrierResponseDto>> GetCarriersByUserIdAsync(int userId)
    {
        var carriers = await _context.Carriers
            .Where(c => c.UserId == userId)
            .Include(c => c.User)
            .OrderByDescending(c => c.StartDate)
            .ToListAsync();

        return carriers.Select(MapToResponseDto);
    }

    public async Task<CarrierResponseDto?> GetCarrierByIdAsync(int id)
    {
        var carrier = await _context.Carriers
            .Include(c => c.User)
            .FirstOrDefaultAsync(c => c.Id == id);

        return carrier != null ? MapToResponseDto(carrier) : null;
    }

    public async Task<CarrierResponseDto> CreateCarrierAsync(CreateCarrierDto carrierDto, int userId)
    {
        // Validate user exists
        var user = await _context.Users.FindAsync(userId);
        if (user == null)
        {
            throw new ArgumentException("User not found", nameof(userId));
        }

        // Check for overlapping employment
        var hasOverlap = await CheckForOverlappingEmploymentAsync(userId, carrierDto.StartDate, carrierDto.EndDate);
        if (hasOverlap)
        {
            throw new InvalidOperationException("Employment dates overlap with existing carrier record");
        }

        var carrier = new Carrier
        {
            CompanyName = carrierDto.CompanyName,
            Position = carrierDto.Position,
            Description = carrierDto.Description,
            StartDate = carrierDto.StartDate,
            EndDate = carrierDto.EndDate,
            UserId = userId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Carriers.Add(carrier);
        await _context.SaveChangesAsync();

        // Load the user for response
        await _context.Entry(carrier).Reference(c => c.User).LoadAsync();

        return MapToResponseDto(carrier);
    }

    public async Task<CarrierResponseDto?> UpdateCarrierAsync(int id, UpdateCarrierDto carrierDto)
    {
        var carrier = await _context.Carriers
            .Include(c => c.User)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (carrier == null)
            return null;

        // Check for overlapping employment (exclude current record)
        var hasOverlap = await CheckForOverlappingEmploymentAsync(carrier.UserId, carrierDto.StartDate, carrierDto.EndDate, id);
        if (hasOverlap)
        {
            throw new InvalidOperationException("Employment dates overlap with existing carrier record");
        }

        carrier.CompanyName = carrierDto.CompanyName;
        carrier.Position = carrierDto.Position;
        carrier.Description = carrierDto.Description;
        carrier.StartDate = carrierDto.StartDate;
        carrier.EndDate = carrierDto.EndDate;
        carrier.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return MapToResponseDto(carrier);
    }

    public async Task<bool> DeleteCarrierAsync(int id)
    {
        var carrier = await _context.Carriers.FindAsync(id);
        if (carrier == null)
            return false;

        _context.Carriers.Remove(carrier);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<IEnumerable<CarrierResponseDto>> GetCurrentJobsAsync()
    {
        var currentJobs = await _context.Carriers
            .Where(c => c.EndDate == null)
            .Include(c => c.User)
            .OrderBy(c => c.CompanyName)
            .ToListAsync();

        return currentJobs.Select(MapToResponseDto);
    }

    public async Task<IEnumerable<CarrierResponseDto>> GetCarrierHistoryByUserIdAsync(int userId)
    {
        var carriers = await _context.Carriers
            .Where(c => c.UserId == userId)
            .Include(c => c.User)
            .OrderByDescending(c => c.StartDate)
            .ToListAsync();

        return carriers.Select(MapToResponseDto);
    }

    private CarrierResponseDto MapToResponseDto(Carrier carrier)
    {
        return new CarrierResponseDto
        {
            Id = carrier.Id,
            CompanyName = carrier.CompanyName,
            Position = carrier.Position,
            Description = carrier.Description,
            StartDate = carrier.StartDate,
            EndDate = carrier.EndDate,
            IsCurrentJob = carrier.IsCurrentJob,
            DurationInDays = carrier.DurationInDays,
            UserId = carrier.UserId,
            User = carrier.User != null ? new UserSummaryDto
            {
                Id = carrier.User.Id,
                Username = carrier.User.Username,
                FirstName = carrier.User.FirstName,
                LastName = carrier.User.LastName,
                Email = carrier.User.Email
            } : null
        };
    }

    private async Task<bool> CheckForOverlappingEmploymentAsync(int userId, DateTime startDate, DateTime? endDate, int? excludeId = null)
    {
        var query = _context.Carriers
            .Where(c => c.UserId == userId);

        if (excludeId.HasValue)
        {
            query = query.Where(c => c.Id != excludeId.Value);
        }

        var existingCarriers = await query.ToListAsync();

        foreach (var existing in existingCarriers)
        {
            var existingStart = existing.StartDate;
            var existingEnd = existing.EndDate ?? DateTime.Now;
            var newEnd = endDate ?? DateTime.Now;

            // Check if dates overlap
            if (startDate <= existingEnd && newEnd >= existingStart)
            {
                return true;
            }
        }

        return false;
    }
}