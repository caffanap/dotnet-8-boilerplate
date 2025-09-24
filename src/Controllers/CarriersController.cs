using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Contact.DTOs;
using Contact.Interfaces;
using System.Security.Claims;

namespace Contact.Controllers;

[ApiController]
[Route("api/carrier")]
[Authorize]
public class CarriersController : BaseController
{
    private readonly ICarrierService _carrierService;

    public CarriersController(ICarrierService carrierService)
    {
        _carrierService = carrierService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<IEnumerable<CarrierResponseDto>>>> GetAllCarriers()
    {
        try
        {
            var carriers = await _carrierService.GetAllCarriersAsync();
            return Ok(ApiResponse.Success(carriers, "Carriers retrieved successfully"));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse.Error($"An error occurred while retrieving carriers: {ex.Message}"));
        }
    }

    [HttpGet("my-carriers")]
    public async Task<ActionResult<ApiResponse<IEnumerable<CarrierResponseDto>>>> GetMyCarriers()
    {
        try
        {
            var userIdClaim = User.FindFirst("id")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out int userId))
            {
                return BadRequest(ApiResponse.Error("Invalid user ID"));
            }

            var carriers = await _carrierService.GetCarriersByUserIdAsync(userId);
            return Ok(ApiResponse.Success(carriers, "My carriers retrieved successfully"));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse.Error($"An error occurred while retrieving carriers: {ex.Message}"));
        }
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<CarrierResponseDto>>> GetCarrier(int id)
    {
        try
        {
            var carrier = await _carrierService.GetCarrierByIdAsync(id);
            
            if (carrier == null)
            {
                return NotFound(ApiResponse.Error($"Carrier with ID {id} not found"));
            }

            return Ok(ApiResponse.Success(carrier, "Carrier retrieved successfully"));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse.Error($"An error occurred while retrieving the carrier: {ex.Message}"));
        }
    }

    [HttpGet("current-jobs")]
    public async Task<ActionResult<ApiResponse<IEnumerable<CarrierResponseDto>>>> GetCurrentJobs()
    {
        try
        {
            var currentJobs = await _carrierService.GetCurrentJobsAsync();
            return Ok(ApiResponse.Success(currentJobs, "Current jobs retrieved successfully"));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse.Error($"An error occurred while retrieving current jobs: {ex.Message}"));
        }
    }

    [HttpGet("my-history")]
    public async Task<ActionResult<ApiResponse<IEnumerable<CarrierResponseDto>>>> GetMyCarrierHistory()
    {
        try
        {
            var userIdClaim = User.FindFirst("id")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out int userId))
            {
                return BadRequest(ApiResponse.Error("Invalid user ID"));
            }

            var history = await _carrierService.GetCarrierHistoryByUserIdAsync(userId);
            return Ok(ApiResponse.Success(history, "My career history retrieved successfully"));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse.Error($"An error occurred while retrieving career history: {ex.Message}"));
        }
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<CarrierResponseDto>>> CreateCarrier(CreateCarrierDto createCarrierDto)
    {
        try
        {
            // Get the userId from the JWT middleware
            var userId = HttpContext.Items["UserId"] as int?;
            if (userId == null)
            {
                return Unauthorized(ApiResponse.Error("User authentication required"));
            }

            var carrier = await _carrierService.CreateCarrierAsync(createCarrierDto, userId.Value);
            return CreatedAtAction(nameof(GetCarrier), new { id = carrier.Id }, 
                ApiResponse.Success(carrier, "Carrier created successfully"));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse.Error(ex.Message));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse.Error($"An error occurred while creating the carrier: {ex.Message}"));
        }
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<ApiResponse<CarrierResponseDto>>> UpdateCarrier(int id, UpdateCarrierDto updateCarrierDto)
    {
        try
        {
            var updatedCarrier = await _carrierService.UpdateCarrierAsync(id, updateCarrierDto);
            
            if (updatedCarrier == null)
            {
                return NotFound(ApiResponse.Error($"Carrier with ID {id} not found"));
            }

            return Ok(ApiResponse.Success(updatedCarrier, "Carrier updated successfully"));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse.Error(ex.Message));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse.Error($"An error occurred while updating the carrier: {ex.Message}"));
        }
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult<ApiResponse>> DeleteCarrier(int id)
    {
        try
        {
            var deleted = await _carrierService.DeleteCarrierAsync(id);
            
            if (!deleted)
            {
                return NotFound(ApiResponse.Error($"Carrier with ID {id} not found"));
            }

            return Ok(ApiResponse.Deleted("Carrier deleted successfully"));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse.Error($"An error occurred while deleting the carrier: {ex.Message}"));
        }
    }
}