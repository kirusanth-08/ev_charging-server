// Controllers/AuthController.cs
// API controller for authentication endpoints
// Supports login for all user roles (StationOperator, Backoffice, EvOwner)
// Returns JWT tokens upon successful authentication
// Includes a test endpoint to verify API is running

using EVCharging.DTO;
using EVCharging.Services;
using Microsoft.AspNetCore.Mvc;

namespace EVCharging.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AuthService _authService;

        public AuthController(AuthService authService)
        {
            _authService = authService;
        }

        /// <summary>
        /// User login endpoint - supports all user roles
        /// </summary>
        /// <param name="request">Login credentials (Username/NIC and Password)</param>
        /// <returns>JWT token and user information if successful</returns>
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            try
            {
                // Validate request
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                // Authenticate user
                var loginResponse = await _authService.LoginAsync(request);

                if (loginResponse == null)
                {
                    return Unauthorized(new { message = "Invalid username or password" });
                }

                return Ok(new
                {
                    success = true,
                    message = "Login successful",
                    data = loginResponse
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error during login",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Test endpoint to verify API is running
        /// </summary>
        /// <returns>API status</returns>
        [HttpGet("test")]
        public IActionResult Test()
        {
            return Ok(new
            {
                success = true,
                message = "EV Charging API is running",
                timestamp = DateTime.UtcNow
            });
        }
    }
}
