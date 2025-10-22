// Controllers/StationOperatorInvitationController.cs
// API controller for Station Operator invitations
// Supports sending invitations, verifying tokens, completing registration
// Includes endpoints for Backoffice to manage invitations

using System;
using System.Collections.Generic;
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
    public class StationOperatorInvitationController : ControllerBase
    {
        private readonly StationOperatorInvitationService _invitationService;
        private readonly EmailService _emailService;
        private readonly IConfiguration _configuration;

        public StationOperatorInvitationController(
            StationOperatorInvitationService invitationService,
            EmailService emailService,
            IConfiguration configuration)
        {
            _invitationService = invitationService;
            _emailService = emailService;
            _configuration = configuration;
        }

        /// <summary>
        /// Send invitation email to Station Operator (Backoffice only)
        /// </summary>
        /// <param name="request">Invitation request with email</param>
        /// <returns>Invitation sent confirmation</returns>
        [HttpPost("invite")]
        [Authorize(Roles = "Backoffice")]
        public async Task<IActionResult> SendInvitation([FromBody] SendInvitationRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                // Check if email already exists
                var existingOperator = await _invitationService.GetOperatorByEmailAsync(request.Email);
                if (existingOperator != null)
                {
                    return BadRequest(new 
                    { 
                        success = false, 
                        message = "Station operator with this email already exists" 
                    });
                }

                // Check if there's already a pending invitation
                var pendingInvitation = await _invitationService.GetPendingInvitationByEmailAsync(request.Email);
                if (pendingInvitation != null)
                {
                    return BadRequest(new 
                    { 
                        success = false, 
                        message = "A pending invitation already exists for this email" 
                    });
                }

                // Create invitation token
                var invitation = await _invitationService.CreateInvitationAsync(request.Email);

                // Send invitation email with frontend URL
                var frontendUrl = "http://localhost:5173"; // Your frontend URL
                var registrationLink = $"{frontendUrl}/register-operator?token={invitation.Token}";
                await _emailService.SendInvitationEmailAsync(
                    request.Email, 
                    registrationLink, 
                    invitation.ExpiresAt);

                return Ok(new
                {
                    success = true,
                    message = "Invitation sent successfully",
                    data = new
                    {
                        email = request.Email,
                        invitationId = invitation.Id,
                        expiresAt = invitation.ExpiresAt,
                        registrationLink = registrationLink // Remove in production
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error while sending invitation",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Verify invitation token validity
        /// </summary>
        /// <param name="token">Invitation token</param>
        /// <returns>Token validity status</returns>
        [HttpGet("verify/{token}")]
        [AllowAnonymous]
        public async Task<IActionResult> VerifyInvitation(string token)
        {
            try
            {
                var invitation = await _invitationService.GetInvitationByTokenAsync(token);

                if (invitation == null)
                {
                    return NotFound(new 
                    { 
                        success = false, 
                        message = "Invalid invitation token" 
                    });
                }

                if (invitation.IsUsed)
                {
                    return BadRequest(new 
                    { 
                        success = false, 
                        message = "This invitation has already been used" 
                    });
                }

                if (invitation.ExpiresAt < DateTime.UtcNow)
                {
                    return BadRequest(new 
                    { 
                        success = false, 
                        message = "This invitation has expired" 
                    });
                }

                return Ok(new
                {
                    success = true,
                    message = "Valid invitation token",
                    data = new
                    {
                        email = invitation.Email,
                        expiresAt = invitation.ExpiresAt
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error while verifying invitation",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Complete Station Operator registration using invitation token
        /// </summary>
        /// <param name="request">Registration details</param>
        /// <returns>Registration confirmation</returns>
        [HttpPost("register")]
        [AllowAnonymous]
        public async Task<IActionResult> CompleteRegistration([FromBody] CompleteRegistrationRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                // Verify invitation token
                var invitation = await _invitationService.GetInvitationByTokenAsync(request.Token);

                if (invitation == null)
                {
                    return NotFound(new 
                    { 
                        success = false, 
                        message = "Invalid invitation token" 
                    });
                }

                if (invitation.IsUsed)
                {
                    return BadRequest(new 
                    { 
                        success = false, 
                        message = "This invitation has already been used" 
                    });
                }

                if (invitation.ExpiresAt < DateTime.UtcNow)
                {
                    return BadRequest(new 
                    { 
                        success = false, 
                        message = "This invitation has expired. Please request a new invitation." 
                    });
                }

                // Check if operator ID already exists
                var existingOperator = await _invitationService.GetOperatorByOperatorIdAsync(request.OperatorId);
                if (existingOperator != null)
                {
                    return BadRequest(new 
                    { 
                        success = false, 
                        message = "Operator ID already exists. Please choose a different ID." 
                    });
                }

                // Create Station Operator
                var stationOperator = new StationOperator
                {
                    OperatorId = request.OperatorId,
                    Name = request.Name,
                    Email = invitation.Email,
                    PhoneNumber = request.PhoneNumber,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                await _invitationService.CreateStationOperatorAsync(stationOperator);

                // Create User account
                var user = new User
                {
                    Username = request.OperatorId,
                    Password = BCrypt.Net.BCrypt.HashPassword(request.Password),
                    Role = "StationOperator",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                await _invitationService.CreateUserAccountAsync(user);

                // Mark invitation as used
                await _invitationService.MarkInvitationAsUsedAsync(invitation.Id!);

                return Ok(new
                {
                    success = true,
                    message = "Station Operator registered successfully",
                    data = new
                    {
                        operatorId = stationOperator.OperatorId,
                        name = stationOperator.Name,
                        email = stationOperator.Email,
                        phoneNumber = stationOperator.PhoneNumber
                    }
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
        /// Get all pending invitations (Backoffice only)
        /// </summary>
        /// <returns>List of pending invitations</returns>
        [HttpGet("pending")]
        [Authorize(Roles = "Backoffice")]
        public async Task<IActionResult> GetPendingInvitations()
        {
            try
            {
                var invitations = await _invitationService.GetAllPendingInvitationsAsync();

                return Ok(new
                {
                    success = true,
                    message = "Pending invitations retrieved successfully",
                    count = invitations.Count,
                    data = invitations.Select(i => new
                    {
                        id = i.Id,
                        email = i.Email,
                        token = i.Token,
                        createdAt = i.CreatedAt,
                        expiresAt = i.ExpiresAt,
                        isExpired = i.ExpiresAt < DateTime.UtcNow
                    })
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error while retrieving pending invitations",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Resend invitation email (Backoffice only)
        /// </summary>
        /// <param name="email">Email address</param>
        /// <returns>Resend confirmation</returns>
        [HttpPost("resend")]
        [Authorize(Roles = "Backoffice")]
        public async Task<IActionResult> ResendInvitation([FromBody] ResendInvitationRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                // Get pending invitation
                var invitation = await _invitationService.GetPendingInvitationByEmailAsync(request.Email);
                
                if (invitation == null)
                {
                    return NotFound(new 
                    { 
                        success = false, 
                        message = "No pending invitation found for this email" 
                    });
                }

                // Create new invitation (invalidates old one)
                var newInvitation = await _invitationService.CreateInvitationAsync(request.Email);

                // Send invitation email with frontend URL
                var frontendUrl = "http://localhost:5173"; // Your frontend URL
                var registrationLink = $"{frontendUrl}/register-operator?token={newInvitation.Token}";
                await _emailService.SendInvitationEmailAsync(
                    request.Email, 
                    registrationLink, 
                    newInvitation.ExpiresAt);

                return Ok(new
                {
                    success = true,
                    message = "Invitation resent successfully",
                    data = new
                    {
                        email = request.Email,
                        expiresAt = newInvitation.ExpiresAt
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error while resending invitation",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Cancel pending invitation (Backoffice only)
        /// </summary>
        /// <param name="invitationId">Invitation ID</param>
        /// <returns>Cancellation confirmation</returns>
        [HttpDelete("{invitationId}")]
        [Authorize(Roles = "Backoffice")]
        public async Task<IActionResult> CancelInvitation(string invitationId)
        {
            try
            {
                var result = await _invitationService.CancelInvitationAsync(invitationId);

                if (!result)
                {
                    return NotFound(new 
                    { 
                        success = false, 
                        message = "Invitation not found" 
                    });
                }

                return Ok(new
                {
                    success = true,
                    message = "Invitation cancelled successfully"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error while cancelling invitation",
                    error = ex.Message
                });
            }
        }
    }
}