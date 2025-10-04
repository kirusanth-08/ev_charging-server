using System.Security.Claims;
using EVCharging.DTO;
using EVCharging.Models;
using EVCharging.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EVCharging.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class EvOwnerController : ControllerBase
    {
        private readonly EvOwnerService _evOwnerService;

        public EvOwnerController(EvOwnerService evOwnerService)
        {
            _evOwnerService = evOwnerService;
        }

        /// <summary>
        /// Register new EV Owner account
        /// Public endpoint - no authentication required
        /// </summary>
        /// <param name="request">EV Owner registration details</param>
        /// <returns>Created EV Owner profile</returns>
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterEvOwnerRequest request)
        {
            try
            {
                // Validate request
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                // Register EV Owner
                var evOwner = await _evOwnerService.RegisterEvOwnerAsync(request);

                return CreatedAtAction(
                    nameof(GetEvOwner),
                    new { nic = evOwner.NIC },
                    new
                    {
                        success = true,
                        message = "EV Owner registered successfully",
                        data = new
                        {
                            nic = evOwner.NIC,
                            fullName = evOwner.FullName,
                            email = evOwner.Email,
                            phoneNumber = evOwner.PhoneNumber,
                            isActive = evOwner.IsActive,
                            createdAt = evOwner.CreatedAt
                        }
                    }
                );
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new
                {
                    success = false,
                    message = ex.Message
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error during registration",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Add EV Owner by Backoffice (credentials emailed automatically)
        /// </summary>
        [HttpPost("backoffice/add")]
        [Authorize(Roles = "Backoffice")]
        public async Task<IActionResult> AddEvOwnerByBackoffice([FromBody] RegisterEvOwnerByBackofficeRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                var evOwner = await _evOwnerService.AddEvOwnerByBackofficeAsync(request);

                return CreatedAtAction(
                    nameof(GetEvOwner),
                    new { nic = evOwner.NIC },
                    new
                    {
                        success = true,
                        message = "EV Owner added successfully by Backoffice. Credentials have been emailed.",
                        data = new
                        {
                            nic = evOwner.NIC,
                            fullName = evOwner.FullName,
                            email = evOwner.Email,
                            phoneNumber = evOwner.PhoneNumber,
                            createdAt = evOwner.CreatedAt
                        }
                    }
                );
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error during Backoffice EV Owner creation",
                    error = ex.Message
                });
            }
        }


        /// <summary>
        /// Get EV Owner profile by NIC
        /// Requires authentication - EVOwner can only access their own profile
        /// </summary>
        /// <param name="nic">National Identity Card number</param>
        /// <returns>EV Owner profile</returns>
        [HttpGet("{nic}")]
        [Authorize]
        public async Task<IActionResult> GetEvOwner(string nic)
        {
            try
            {
                // Check authorization - EVOwner can only access their own profile
                var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;
                var currentUserNic = User.FindFirst("nic")?.Value ?? User.FindFirst(ClaimTypes.Name)?.Value;

                if (currentUserRole == "EVOwner" && currentUserNic != nic)
                {
                    return Forbid("You can only access your own profile");
                }

                var evOwner = await _evOwnerService.GetEvOwnerByNicAsync(nic);

                if (evOwner == null)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "EV Owner not found"
                    });
                }

                return Ok(new
                {
                    success = true,
                    message = "EV Owner profile retrieved successfully",
                    data = new
                    {
                        nic = evOwner.NIC,
                        fullName = evOwner.FullName,
                        email = evOwner.Email,
                        phoneNumber = evOwner.PhoneNumber,
                        address = evOwner.Address,
                        vehicleNumber = evOwner.VehicleNumber,
                        vehicleModel = evOwner.VehicleModel,
                        isActive = evOwner.IsActive,
                        createdAt = evOwner.CreatedAt,
                        updatedAt = evOwner.UpdatedAt,
                        deactivatedAt = evOwner.DeactivatedAt
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error while retrieving profile",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Update EV Owner profile
        /// Requires authentication - EVOwner can only update their own profile
        /// </summary>
        /// <param name="nic">National Identity Card number</param>
        /// <param name="request">Updated profile information</param>
        /// <returns>Updated EV Owner profile</returns>
        [HttpPut("{nic}")]
        [Authorize(Roles = "EVOwner,Backoffice")]
        public async Task<IActionResult> UpdateEvOwner(string nic, [FromBody] RegisterEvOwnerRequest request)
        {
            try
            {
                // Validate request
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                // Check authorization - EVOwner can only update their own profile
                var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;
                var currentUserNic = User.FindFirst("nic")?.Value ?? User.FindFirst(ClaimTypes.Name)?.Value;

                if (currentUserRole == "EVOwner" && currentUserNic != nic)
                {
                    return Forbid("You can only update your own profile");
                }

                // Ensure NIC in URL matches NIC in request body
                if (request.NIC != nic)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "NIC in URL must match NIC in request body"
                    });
                }

                var updatedEvOwner = await _evOwnerService.UpdateEvOwnerAsync(nic, request);

                if (updatedEvOwner == null)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "EV Owner not found"
                    });
                }

                return Ok(new
                {
                    success = true,
                    message = "EV Owner profile updated successfully",
                    data = new
                    {
                        nic = updatedEvOwner.NIC,
                        fullName = updatedEvOwner.FullName,
                        email = updatedEvOwner.Email,
                        phoneNumber = updatedEvOwner.PhoneNumber,
                        address = updatedEvOwner.Address,
                        vehicleNumber = updatedEvOwner.VehicleNumber,
                        vehicleModel = updatedEvOwner.VehicleModel,
                        isActive = updatedEvOwner.IsActive,
                        updatedAt = updatedEvOwner.UpdatedAt
                    }
                });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new
                {
                    success = false,
                    message = ex.Message
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error during profile update",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Deactivate EV Owner account (self-service)
        /// EVOwner can deactivate their own account
        /// </summary>
        /// <param name="nic">National Identity Card number</param>
        /// <returns>Success status</returns>
        [HttpPatch("{nic}/deactivate")]
        [Authorize(Roles = "EVOwner,Backoffice")]
        public async Task<IActionResult> DeactivateEvOwner(string nic)
        {
            try
            {
                // Check authorization - EVOwner can only deactivate their own account
                var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;
                var currentUserNic = User.FindFirst("nic")?.Value ?? User.FindFirst(ClaimTypes.Name)?.Value;

                if (currentUserRole == "EVOwner" && currentUserNic != nic)
                {
                    return Forbid("You can only deactivate your own account");
                }

                var result = await _evOwnerService.DeactivateEvOwnerAsync(nic);

                if (!result)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "EV Owner not found or already deactivated"
                    });
                }

                return Ok(new
                {
                    success = true,
                    message = "EV Owner account deactivated successfully. Contact backoffice to reactivate."
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error during deactivation",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Reactivate EV Owner account (admin only)
        /// Only Backoffice users can reactivate deactivated accounts
        /// </summary>
        /// <param name="nic">National Identity Card number</param>
        /// <returns>Success status</returns>
        [HttpPatch("{nic}/reactivate")]
        [Authorize(Roles = "Backoffice")]
        public async Task<IActionResult> ReactivateEvOwner(string nic)
        {
            try
            {
                var result = await _evOwnerService.ReactivateEvOwnerAsync(nic);

                if (!result)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "EV Owner not found or already active"
                    });
                }

                return Ok(new
                {
                    success = true,
                    message = "EV Owner account reactivated successfully"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error during reactivation",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Get all EV Owners (admin only)
        /// Returns list of all EV Owners for backoffice management
        /// </summary>
        /// <returns>List of all EV Owners</returns>
        [HttpGet]
        [Authorize(Roles = "Backoffice")]
        public async Task<IActionResult> GetAllEvOwners()
        {
            try
            {
                var evOwners = await _evOwnerService.GetAllEvOwnersAsync();

                return Ok(new
                {
                    success = true,
                    message = "EV Owners retrieved successfully",
                    count = evOwners.Count,
                    data = evOwners.Select(e => new
                    {
                        nic = e.NIC,
                        fullName = e.FullName,
                        email = e.Email,
                        phoneNumber = e.PhoneNumber,
                        vehicleNumber = e.VehicleNumber,
                        vehicleModel = e.VehicleModel,
                        isActive = e.IsActive,
                        createdAt = e.CreatedAt,
                        deactivatedAt = e.DeactivatedAt
                    })
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error while retrieving EV Owners",
                    error = ex.Message
                });
            }
        }
    }
}
