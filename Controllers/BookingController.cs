// Controllers/BookingController.cs

using System.Security.Claims;
using EVCharging.DTO;
using EVCharging.Models;
using EVCharging.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;

namespace EVCharging.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class BookingController : ControllerBase
    {
        private readonly BookingService _bookingService;
        private readonly StationService _stationService;

        public BookingController(BookingService bookingService, StationService stationService)
        {
            _bookingService = bookingService;
            _stationService = stationService;
        }

        /// <summary>
        /// Create new booking (EVOwner only, within 7 days rule)
        /// </summary>
        /// <param name="request">Booking details</param>
        /// <returns>Created booking</returns>
        [HttpPost]
        [Authorize(Roles = "EVOwner")]
        public async Task<IActionResult> CreateBooking([FromBody] CreateBookingRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                var evOwnerNic = User.FindFirst("nic")?.Value ?? User.FindFirst(ClaimTypes.Name)?.Value;
                if (string.IsNullOrEmpty(evOwnerNic))
                {
                    return BadRequest("EV Owner NIC not found in token");
                }

                var booking = await _bookingService.CreateBookingAsync(evOwnerNic, request);

                return CreatedAtAction(
                    nameof(GetBooking),
                    new { bookingId = booking.BookingId },
                    new
                    {
                        success = true,
                        message = "Booking created successfully. Waiting for approval.",
                        data = await MapToBookingResponse(booking)
                    }
                );
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error during booking creation",
                    error = ex.Message
                });
            }
        }


        /// <summary>
        /// Create new booking (Backoffice only, can create on behalf of any EV Owner)
        /// </summary>
        [HttpPost("backoffice")]
        [Authorize(Roles = "Backoffice")]
        public async Task<IActionResult> BackOfficeCreateBooking([FromBody] BackofficeCreateBookingRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                var booking = await _bookingService.CreateBookingByBackofficeAsync(request);

                return CreatedAtAction(
                    nameof(GetBooking),
                    new { bookingId = booking.BookingId },
                    new
                    {
                        success = true,
                        message = "Booking created successfully by backoffice. Waiting for approval.",
                        data = await MapToBookingResponse(booking)
                    }
                );
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error during booking creation",
                    error = ex.Message
                });
            }
        }



        /// <summary>
        /// Get booking details
        /// </summary>
        /// <param name="bookingId">Booking ID</param>
        /// <returns>Booking details</returns>
        [HttpGet("{bookingId}")]
        public async Task<IActionResult> GetBooking(string bookingId)
        {
            try
            {
                var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;
                var currentUserNic = User.FindFirst("nic")?.Value ?? User.FindFirst(ClaimTypes.Name)?.Value;

                var bookings = await _bookingService.GetStationBookingsAsync(""); // We'll filter this
                var booking = bookings.FirstOrDefault(b => b.BookingId == bookingId);

                if (booking == null)
                {
                    return NotFound(new { success = false, message = "Booking not found" });
                }

                // Authorization check - EVOwner can only see their own bookings
                if (currentUserRole == "EVOwner" && booking.EvOwnerNic != currentUserNic)
                {
                    return Forbid("You can only access your own bookings");
                }

                return Ok(new
                {
                    success = true,
                    message = "Booking retrieved successfully",
                    data = await MapToBookingResponse(booking)
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error while retrieving booking",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Update booking (EVOwner only, 12-hour rule)
        /// </summary>
        [HttpPut("{bookingId}")]
        [Authorize(Roles = "EVOwner")]
        public async Task<IActionResult> UpdateBooking(string bookingId, [FromBody] UpdateBookingRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                var evOwnerNic = User.FindFirst("nic")?.Value ?? User.FindFirst(ClaimTypes.Name)?.Value;
                if (string.IsNullOrEmpty(evOwnerNic))
                {
                    return BadRequest(new { success = false, message = "EV Owner NIC not found in token" });
                }

                var updatedBooking = await _bookingService.UpdateBookingAsync(bookingId, evOwnerNic, request);

                if (updatedBooking == null)
                {
                    return NotFound(new { success = false, message = "Booking not found or unauthorized" });
                }

                return Ok(new
                {
                    success = true,
                    message = "Booking updated successfully",
                    data = await MapToBookingResponse(updatedBooking)
                });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error during booking update",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Update booking (Backoffice only, bypasses ownership check but enforces 12-hour rule)
        /// </summary>
        [HttpPut("backoffice/{bookingId}")]
        [Authorize(Roles = "Backoffice")]
        public async Task<IActionResult> BackOfficeUpdateBooking(string bookingId, [FromBody] UpdateBookingRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                var updatedBooking = await _bookingService.UpdateBookingByBackofficeAsync(bookingId, request);

                if (updatedBooking == null)
                {
                    return NotFound(new { success = false, message = "Booking not found" });
                }

                return Ok(new
                {
                    success = true,
                    message = "Booking updated successfully",
                    data = await MapToBookingResponse(updatedBooking)
                });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error during booking update",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Cancel booking (EVOwner only, 12-hour rule)
        /// </summary>
        [HttpDelete("{bookingId}")]
        [Authorize(Roles = "EVOwner")]
        public async Task<IActionResult> CancelBooking(string bookingId, [FromBody] CancelBookingRequest request)
        {
            try
            {
                var evOwnerNic = User.FindFirst("nic")?.Value ?? User.FindFirst(ClaimTypes.Name)?.Value;
                if (string.IsNullOrEmpty(evOwnerNic))
                {
                    return BadRequest(new { success = false, message = "EV Owner NIC not found in token" });
                }

                var result = await _bookingService.CancelBookingAsync(bookingId, evOwnerNic, request.Reason);

                if (!result)
                {
                    return NotFound(new { success = false, message = "Booking not found or unauthorized" });
                }

                return Ok(new
                {
                    success = true,
                    message = "Booking cancelled successfully"
                });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error during booking cancellation",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Cancel booking (Backoffice only, bypasses ownership check but enforces 12-hour rule)
        /// </summary>
        [HttpDelete("backoffice/{bookingId}")]
        [Authorize(Roles = "Backoffice")]
        public async Task<IActionResult> BackOfficeCancelBooking(string bookingId, [FromBody] CancelBookingRequest request)
        {
            try
            {
                var result = await _bookingService.CancelBookingByBackofficeAsync(bookingId, request.Reason);

                if (!result)
                {
                    return NotFound(new { success = false, message = "Booking not found" });
                }

                return Ok(new
                {
                    success = true,
                    message = "Booking cancelled successfully"
                });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error during booking cancellation",
                    error = ex.Message
                });
            }
        }
        /// <summary>
        /// Get pending bookings for current EV Owner
        /// </summary>
        /// <returns>List of pending bookings</returns>
        [HttpGet("pending")]
        [Authorize(Roles = "EVOwner")]
        public async Task<IActionResult> GetPendingBookings()
        {
            try
            {
                var evOwnerNic = User.FindFirst("nic")?.Value ?? User.FindFirst(ClaimTypes.Name)?.Value;
                if (string.IsNullOrEmpty(evOwnerNic))
                {
                    return BadRequest("EV Owner NIC not found in token");
                }

                var bookings = await _bookingService.GetBookingsByStatusAsync(evOwnerNic, "Pending");
                var bookingResponses = new List<BookingResponse>();

                foreach (var booking in bookings)
                {
                    bookingResponses.Add(await MapToBookingResponse(booking));
                }

                return Ok(new
                {
                    success = true,
                    message = "Pending bookings retrieved successfully",
                    count = bookingResponses.Count,
                    data = bookingResponses
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error while retrieving pending bookings",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Get upcoming approved bookings for current EV Owner
        /// </summary>
        /// <returns>List of upcoming bookings</returns>
        [HttpGet("upcoming")]
        [Authorize(Roles = "EVOwner")]
        public async Task<IActionResult> GetUpcomingBookings()
        {
            try
            {
                var evOwnerNic = User.FindFirst("nic")?.Value ?? User.FindFirst(ClaimTypes.Name)?.Value;
                if (string.IsNullOrEmpty(evOwnerNic))
                {
                    return BadRequest("EV Owner NIC not found in token");
                }

                var bookings = await _bookingService.GetUpcomingBookingsAsync(evOwnerNic);
                var bookingResponses = new List<BookingResponse>();

                foreach (var booking in bookings)
                {
                    bookingResponses.Add(await MapToBookingResponse(booking));
                }

                return Ok(new
                {
                    success = true,
                    message = "Upcoming bookings retrieved successfully",
                    count = bookingResponses.Count,
                    data = bookingResponses
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error while retrieving upcoming bookings",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Get charging history for current EV Owner
        /// </summary>
        /// <returns>List of completed bookings</returns>
        [HttpGet("history")]
        [Authorize(Roles = "EVOwner")]
        public async Task<IActionResult> GetChargingHistory()
        {
            try
            {
                var evOwnerNic = User.FindFirst("nic")?.Value ?? User.FindFirst(ClaimTypes.Name)?.Value;
                if (string.IsNullOrEmpty(evOwnerNic))
                {
                    return BadRequest("EV Owner NIC not found in token");
                }

                var bookings = await _bookingService.GetChargingHistoryAsync(evOwnerNic);
                var bookingResponses = new List<BookingResponse>();

                foreach (var booking in bookings)
                {
                    bookingResponses.Add(await MapToBookingResponse(booking));
                }

                return Ok(new
                {
                    success = true,
                    message = "Charging history retrieved successfully",
                    count = bookingResponses.Count,
                    data = bookingResponses
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error while retrieving charging history",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Approve booking (StationOperator only)
        /// </summary>
        /// <param name="bookingId">Booking ID</param>
        /// <returns>Approved booking with QR code</returns>
        [HttpPatch("{bookingId}/approve")]
        [Authorize(Roles = "StationOperator")]
        public async Task<IActionResult> ApproveBooking(string bookingId)
        {
            try
            {
                var operatorId = User.FindFirst(ClaimTypes.Name)?.Value;
                if (string.IsNullOrEmpty(operatorId))
                {
                    return BadRequest("Operator ID not found in token");
                }

                var approvedBooking = await _bookingService.ApproveBookingAsync(bookingId, operatorId);

                if (approvedBooking == null)
                {
                    return NotFound(new { success = false, message = "Booking not found or not pending" });
                }

                return Ok(new
                {
                    success = true,
                    message = "Booking approved successfully. QR code generated.",
                    data = await MapToBookingResponse(approvedBooking)
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error during booking approval",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Confirm booking arrival via QR code scan (StationOperator only)
        /// </summary>
        /// <param name="request">QR code scan data</param>
        /// <returns>Confirmed booking</returns>
        [HttpPost("confirm-arrival")]
        [Authorize(Roles = "StationOperator")]
        public async Task<IActionResult> ConfirmArrival([FromBody] QrCodeScanRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                var operatorId = User.FindFirst(ClaimTypes.Name)?.Value;
                if (string.IsNullOrEmpty(operatorId))
                {
                    return BadRequest("Operator ID not found in token");
                }

                var confirmedBooking = await _bookingService.ConfirmBookingArrivalAsync(request.QrCode, operatorId);

                return Ok(new
                {
                    success = true,
                    message = "EV Owner arrival confirmed. Charging session can begin.",
                    data = await MapToBookingResponse(confirmedBooking)
                });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error during arrival confirmation",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Complete charging session (StationOperator only)
        /// </summary>
        /// <param name="bookingId">Booking ID</param>
        /// <param name="request">Completion details</param>
        /// <returns>Completed booking</returns>
        [HttpPatch("{bookingId}/complete")]
        [Authorize(Roles = "StationOperator")]
        public async Task<IActionResult> CompleteBooking(string bookingId, [FromBody] CompleteBookingRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                var operatorId = User.FindFirst(ClaimTypes.Name)?.Value;
                if (string.IsNullOrEmpty(operatorId))
                {
                    return BadRequest("Operator ID not found in token");
                }

                var completedBooking = await _bookingService.CompleteBookingAsync(
                    bookingId,
                    operatorId,
                    request.EnergyConsumed,
                    request.Cost
                );

                if (completedBooking == null)
                {
                    return NotFound(new { success = false, message = "Booking not found or not confirmed" });
                }

                return Ok(new
                {
                    success = true,
                    message = "Charging session completed successfully",
                    data = await MapToBookingResponse(completedBooking)
                });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error during booking completion",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Get all bookings for station operator (StationOperator only)
        /// </summary>
        /// <param name="stationId">Station ID (optional filter)</param>
        /// <returns>List of bookings</returns>
        [HttpGet("operator/bookings")]
        [Authorize(Roles = "StationOperator")]
        public async Task<IActionResult> GetOperatorBookings([FromQuery] string? stationId = null)
        {
            try
            {
                var operatorId = User.FindFirst(ClaimTypes.Name)?.Value;
                if (string.IsNullOrEmpty(operatorId))
                {
                    return BadRequest("Operator ID not found in token");
                }

                // If no stationId provided, get all stations for this operator
                // This would require a method to get operator's stations
                var bookings = await _bookingService.GetStationBookingsAsync(stationId ?? "");
                var bookingResponses = new List<BookingResponse>();

                foreach (var booking in bookings)
                {
                    bookingResponses.Add(await MapToBookingResponse(booking));
                }

                return Ok(new
                {
                    success = true,
                    message = "Station bookings retrieved successfully",
                    count = bookingResponses.Count,
                    data = bookingResponses
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error while retrieving station bookings",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Get booking statistics for EV Owner
        /// </summary>
        /// <returns>Booking statistics</returns>
        [HttpGet("statistics")]
        [Authorize(Roles = "EVOwner")]
        public async Task<IActionResult> GetBookingStatistics()
        {
            try
            {
                var evOwnerNic = User.FindFirst("nic")?.Value ?? User.FindFirst(ClaimTypes.Name)?.Value;
                if (string.IsNullOrEmpty(evOwnerNic))
                {
                    return BadRequest("EV Owner NIC not found in token");
                }

                var pendingCount = await _bookingService.GetPendingBookingsCountAsync(evOwnerNic);
                var upcomingCount = await _bookingService.GetApprovedUpcomingBookingsCountAsync(evOwnerNic);
                var completedBookings = await _bookingService.GetChargingHistoryAsync(evOwnerNic);

                var totalEnergyConsumed = completedBookings.Sum(b => b.EnergyConsumed ?? 0);
                var totalCost = completedBookings.Sum(b => b.Cost ?? 0);

                return Ok(new
                {
                    success = true,
                    message = "Booking statistics retrieved successfully",
                    data = new
                    {
                        pendingBookings = pendingCount,
                        upcomingBookings = upcomingCount,
                        completedBookings = completedBookings.Count,
                        totalEnergyConsumed = Math.Round(totalEnergyConsumed, 2),
                        totalCost = Math.Round(totalCost, 2),
                        averageEnergyPerSession = completedBookings.Count > 0
                            ? Math.Round(totalEnergyConsumed / completedBookings.Count, 2)
                            : 0,
                        averageCostPerSession = completedBookings.Count > 0
                            ? Math.Round((double)(totalCost / completedBookings.Count), 2)
                            : 0
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error while retrieving booking statistics",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Get all booking details (Backoffice only)
        /// </summary>
        /// <param name="status">Optional status filter</param>
        /// <param name="evOwnerNic">Optional EV Owner NIC filter</param>
        /// <param name="stationId">Optional station ID filter</param>
        /// <returns>List of all bookings with filters</returns>
        [HttpGet("backoffice/all")]
        [Authorize(Roles = "Backoffice")]
        public async Task<IActionResult> GetAllBookings(
            [FromQuery] string? status = null,
            [FromQuery] string? evOwnerNic = null,
            [FromQuery] string? stationId = null)
        {
            try
            {
                var filter = Builders<Booking>.Filter.Empty;

                // Apply status filter if provided
                if (!string.IsNullOrEmpty(status))
                {
                    filter &= Builders<Booking>.Filter.Eq(b => b.Status, status);
                }

                // Apply EV Owner NIC filter if provided
                if (!string.IsNullOrEmpty(evOwnerNic))
                {
                    filter &= Builders<Booking>.Filter.Eq(b => b.EvOwnerNic, evOwnerNic);
                }

                // Apply station filter if provided
                if (!string.IsNullOrEmpty(stationId))
                {
                    filter &= Builders<Booking>.Filter.Eq(b => b.StationId, stationId);
                }

                var bookings = await _bookingService.GetFilteredBookingsAsync(filter);
                var bookingResponses = new List<BookingResponse>();

                foreach (var booking in bookings)
                {
                    bookingResponses.Add(await MapToBookingResponse(booking));
                }

                return Ok(new
                {
                    success = true,
                    message = "Bookings retrieved successfully",
                    count = bookingResponses.Count,
                    data = bookingResponses
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error while retrieving bookings",
                    error = ex.Message
                });
            }
        }

        #region Private Helper Methods

        /// <summary>
        /// Map Booking entity to BookingResponse DTO
        /// </summary>
        /// <param name="booking">Booking entity</param>
        /// <returns>BookingResponse DTO</returns>
        private async Task<BookingResponse> MapToBookingResponse(Booking booking)
        {
            // Get station details for additional information
            var stationBookings = await _bookingService.GetStationBookingsAsync(booking.StationId);
            var station = await GetStationDetailsAsync(booking.StationId);

            return new BookingResponse
            {
                BookingId = booking.BookingId,
                EvOwnerNic = booking.EvOwnerNic,
                StationId = booking.StationId,
                StationName = station?.StationName ?? "Unknown Station",
                StationLocation = station?.Location ?? "Unknown Location",
                SlotNumber = booking.SlotNumber,
                ReservationDateTime = booking.ReservationDateTime,
                Duration = booking.Duration,
                Status = booking.Status,
                QrCode = booking.QrCode,
                EnergyConsumed = booking.EnergyConsumed,
                Cost = booking.Cost,
                CancelReason = booking.CancelReason,
                ApprovedBy = booking.ApprovedBy,
                ApprovedAt = booking.ApprovedAt,
                ConfirmedAt = booking.ConfirmedAt,
                CompletedAt = booking.CompletedAt,
                CancelledAt = booking.CancelledAt,
                CreatedAt = booking.CreatedAt,
                UpdatedAt = booking.UpdatedAt,
                CanModify = CanModifyBooking(booking),
                CanCancel = CanCancelBooking(booking),
                TimeUntilReservation = GetTimeUntilReservation(booking.ReservationDateTime),
                IsExpired = booking.ReservationDateTime.AddHours(booking.Duration) < DateTime.UtcNow &&
                           booking.Status != "Completed" && booking.Status != "Cancelled"
            };
        }

        /// <summary>
        /// Get station details (this would typically call StationService)
        /// </summary>
        /// <param name="stationId">Station ID</param>
        /// <returns>Station information or null</returns>
        private async Task<dynamic?> GetStationDetailsAsync(string stationId)
        {
            try
            {
                // This is a placeholder - you would implement this based on your StationService
                // For now, returning a basic structure
                return new
                {
                    StationName = $"Station {stationId}",
                    Location = "Location details would come from StationService"
                };
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Check if booking can be modified (12-hour rule)
        /// </summary>
        /// <param name="booking">Booking to check</param>
        /// <returns>True if booking can be modified</returns>
        private bool CanModifyBooking(Booking booking)
        {
            if (booking.Status != "Pending" && booking.Status != "Approved")
                return false;

            var hoursUntilReservation = (booking.ReservationDateTime - DateTime.UtcNow).TotalHours;
            return hoursUntilReservation >= 12;
        }

        /// <summary>
        /// Check if booking can be cancelled (12-hour rule)
        /// </summary>
        /// <param name="booking">Booking to check</param>
        /// <returns>True if booking can be cancelled</returns>
        private bool CanCancelBooking(Booking booking)
        {
            if (booking.Status == "Cancelled" || booking.Status == "Completed")
                return false;

            var hoursUntilReservation = (booking.ReservationDateTime - DateTime.UtcNow).TotalHours;
            return hoursUntilReservation >= 12;
        }

        /// <summary>
        /// Get human-readable time until reservation
        /// </summary>
        /// <param name="reservationDateTime">Reservation date time</param>
        /// <returns>Formatted time string</returns>
        private string GetTimeUntilReservation(DateTime reservationDateTime)
        {
            var timeSpan = reservationDateTime - DateTime.UtcNow;

            if (timeSpan.TotalMinutes < 0)
                return "Past due";

            if (timeSpan.TotalHours < 1)
                return $"{(int)timeSpan.TotalMinutes} minutes";

            if (timeSpan.TotalDays < 1)
                return $"{(int)timeSpan.TotalHours} hours, {timeSpan.Minutes} minutes";

            return $"{(int)timeSpan.TotalDays} days, {timeSpan.Hours} hours";
        }

        #endregion
    }

    #region DTO Classes (These should typically be in separate files)

    public class BookingResponse
    {
        public string BookingId { get; set; } = string.Empty;
        public string EvOwnerNic { get; set; } = string.Empty;
        public string StationId { get; set; } = string.Empty;
        public string StationName { get; set; } = string.Empty;
        public string StationLocation { get; set; } = string.Empty;
        public int SlotNumber { get; set; }
        public DateTime ReservationDateTime { get; set; }
        public int Duration { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? QrCode { get; set; }
        public double? EnergyConsumed { get; set; }
        public decimal? Cost { get; set; }
        public string? CancelReason { get; set; }
        public string? ApprovedBy { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public DateTime? ConfirmedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public DateTime? CancelledAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public bool CanModify { get; set; }
        public bool CanCancel { get; set; }
        public string TimeUntilReservation { get; set; } = string.Empty;
        public bool IsExpired { get; set; }
    }

    //public class CreateBookingRequest
    //{
    //    public string StationId { get; set; } = string.Empty;
    //    public int SlotNumber { get; set; }
    //    public DateTime ReservationDateTime { get; set; }
    //    public int Duration { get; set; }
    //}

    //public class UpdateBookingRequest
    //{
    //    public DateTime? ReservationDateTime { get; set; }
    //    public int? Duration { get; set; }
    //}

    public class CancelBookingRequest
    {
        public string? Reason { get; set; }
    }

    public class QrCodeScanRequest
    {
        public string QrCode { get; set; } = string.Empty;
    }

    public class CompleteBookingRequest
    {
        public double EnergyConsumed { get; set; }
        public decimal Cost { get; set; }
    }

    #endregion
}
