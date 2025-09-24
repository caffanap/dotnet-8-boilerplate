using Microsoft.AspNetCore.Mvc;
using Contact.DTOs;
using Contact.Interfaces;

namespace Contact.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : BaseController
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    public async Task<ActionResult<ApiResponse<AuthResponseDto>>> Register(RegisterDto registerDto)
    {
        try
        {
            var result = await _authService.RegisterAsync(registerDto);
            
            if (result == null)
            {
                return BadRequest(ApiResponse.Error("User with this email or username already exists"));
            }

            return Ok(ApiResponse.Created(result, "User registered successfully"));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse.Error($"An error occurred during registration: {ex.Message}"));
        }
    }

    [HttpPost("login")]
    public async Task<ActionResult<ApiResponse<AuthResponseDto>>> Login(LoginDto loginDto)
    {
        try
        {
            var result = await _authService.LoginAsync(loginDto);
            
            if (result == null)
            {
                return Unauthorized(ApiResponse.Error("Invalid email or password"));
            }

            return Ok(ApiResponse.Success(result, "Login successful"));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse.Error($"An error occurred during login: {ex.Message}"));
        }
    }

    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponseDto>> RefreshToken(RefreshTokenDto refreshTokenDto)
    {
        try
        {
            var result = await _authService.RefreshTokenAsync(refreshTokenDto.RefreshToken);
            
            if (result == null)
            {
                return Unauthorized(ApiResponse.Error("Invalid refresh token"));
            }

            return Ok(ApiResponse.Success(result, "Token refreshed successfully"));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse.Error($"An error occurred during token refresh: {ex.Message}"));
        }
    }

    [HttpPost("revoke")]
    public async Task<IActionResult> RevokeToken(RefreshTokenDto refreshTokenDto)
    {
        try
        {
            var result = await _authService.RevokeTokenAsync(refreshTokenDto.RefreshToken);
            
            if (!result)
            {
                return BadRequest(ApiResponse.Error("Failed to revoke token"));
            }

            return Ok(ApiResponse.Success("Token revoked successfully"));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse.Error($"An error occurred during token revocation: {ex.Message}"));
        }
    }
}