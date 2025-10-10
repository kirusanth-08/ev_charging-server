// Controllers/StationController.cs
// API controller for managing charging stations
// Supports creation, updates, deactivation, and nearby searches
// Includes station availability and statistics endpoints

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
    [Authorize]
    public class StationController : ControllerBase
    {
        private readonly StationService _stationService;
        private readonly BookingService _bookingService;

        public StationController(StationService stationService, BookingService bookingService)
        {
            _stationService = stationService;
            _bookingService = bookingService;
        }

        /// <summary>
        /// Create new charging station (Backoffice only)
        /// </summary>
        /// <param name="request">Station details</param>
        /// <returns>Created station</returns>
        [HttpPost]
        [Authorize(Roles = "Backoffice")]
        public async Task<IActionResult> CreateStation([FromBody] CreateStationRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                // var operatorId = User.FindFirst(ClaimTypes.Name)?.Value;
                // if (string.IsNullOrEmpty(operatorId))
                // {
                //     return BadRequest("Operator ID not found in token");
                // }

                var station = new ChargingStation
                {
                    StationId = request.StationId,
                    Name = request.Name,
                    Location = request.Location,
                    Type = request.Type,
                    Slots = request.Slots,
                    OperatorId = request.OperatorId,
                    IsActive = true
                };

                var createdStation = await _stationService.CreateStationAsync(station);

                return CreatedAtAction(
                    nameof(GetStation),
                    new { stationId = createdStation.StationId },
                    new
                    {
                        success = true,
                        message = "Charging station created successfully",
                        data = MapToStationResponse(createdStation)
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
                    message = "Internal server error during station creation",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Get all active charging stations
        /// </summary>
        /// <returns>List of active stations</returns>
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAllStations()
        {
            try
            {
                var stations = await _stationService.GetAllStationsAsync();
                var stationResponses = stations.Select(MapToStationResponse).ToList();

                return Ok(new
                {
                    success = true,
                    message = "Charging stations retrieved successfully",
                    count = stationResponses.Count,
                    data = stationResponses
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error while retrieving stations",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Get charging station by ID
        /// </summary>
        /// <param name="stationId">Station ID</param>
        /// <returns>Station details</returns>
        [HttpGet("{stationId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetStation(string stationId)
        {
            try
            {
                var station = await _stationService.GetStationByIdAsync(stationId);

                if (station == null)
                {
                    return NotFound(new { success = false, message = "Charging station not found" });
                }

                return Ok(new
                {
                    success = true,
                    message = "Charging station retrieved successfully",
                    data = MapToStationResponse(station)
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error while retrieving station",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Update charging station details (StationOperator only)
        /// </summary>
        /// <param name="stationId">Station ID</param>
        /// <param name="request">Updated station details</param>
        /// <returns>Updated station</returns>
        [HttpPut("{stationId}")]
        [Authorize(Roles = "StationOperator")]
        public async Task<IActionResult> UpdateStation(string stationId, [FromBody] UpdateStationRequest request)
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

                // Check if station exists and belongs to operator
                var existingStation = await _stationService.GetStationByIdAsync(stationId);
                if (existingStation == null)
                {
                    return NotFound(new { success = false, message = "Charging station not found" });
                }

                if (existingStation.OperatorId != operatorId)
                {
                    return Forbid("You can only update your own stations");
                }

                var updatedStationData = new ChargingStation
                {
                    Name = request.Name,
                    Location = request.Location,
                    Type = request.Type,
                    Slots = request.Slots,
                    OperatorId = operatorId
                };

                var updatedStation = await _stationService.UpdateStationAsync(stationId, updatedStationData);

                return Ok(new
                {
                    success = true,
                    message = "Charging station updated successfully",
                    data = MapToStationResponse(updatedStation!)
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error during station update",
                    error = ex.Message
                });
            }
        }

        [HttpPut("backoffice/{stationId}")]
        [Authorize(Roles = "Backoffice")]
        public async Task<IActionResult> UpdateStationByBackoffice(string stationId, [FromBody] UpdateStationRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                // Check if station exists
                var existingStation = await _stationService.GetStationByIdAsync(stationId);
                if (existingStation == null)
                {
                    return NotFound(new { success = false, message = "Charging station not found" });
                }

                // Prepare updated station data (keep OperatorId from existing station if not passed explicitly)
                var updatedStationData = new ChargingStation
                {
                    Name = request.Name,
                    Location = request.Location,
                    Type = request.Type,
                    Slots = request.Slots,
                    OperatorId = request.OperatorId ?? existingStation.OperatorId  // Backoffice may change operator if allowed
                };

                var updatedStation = await _stationService.UpdateStationAsync(stationId, updatedStationData);

                return Ok(new
                {
                    success = true,
                    message = "Charging station updated successfully by backoffice",
                    data = MapToStationResponse(updatedStation!)
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error during backoffice station update",
                    error = ex.Message
                });
            }
        }

      
        /// <summary>
        /// Deactivate charging station (Backoffice only)
        /// </summary>
        /// <param name="stationId">Station ID</param>
        /// <returns>Deactivation confirmation</returns>
        [HttpPut("{stationId}/deactivate")]
        [Authorize(Roles = "Backoffice")]
        public async Task<IActionResult> DeactivateStation(string stationId)
        {
            try
            {
                // Check if station exists
                var station = await _stationService.GetStationByIdAsync(stationId);
                if (station == null)
                {
                    return NotFound(new { success = false, message = "Charging station not found" });
                }

                // Check if station is already inactive
                if (!station.IsActive)
                {
                    return BadRequest(new { success = false, message = "Station is already deactivated" });
                }

                var result = await _stationService.DeactivateStationAsync(stationId);

                if (!result)
                {
                    return BadRequest(new { success = false, message = "Failed to deactivate station" });
                }

                return Ok(new
                {
                    success = true,
                    message = "Charging station deactivated successfully"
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
                    message = "Internal server error during station deactivation",
                    error = ex.Message
                });
            }
        }
        /// <summary>
        /// Find nearby charging stations
        /// </summary>
        /// <param name="latitude">Current latitude</param>
        /// <param name="longitude">Current longitude</param>
        /// <param name="radius">Search radius in kilometers (default: 10km)</param>
        /// <returns>List of nearby stations with distances</returns>
        [HttpGet("nearby")]
        [AllowAnonymous]
        public async Task<IActionResult> FindNearbyStations(
            [FromQuery] double latitude,
            [FromQuery] double longitude,
            [FromQuery] double radius = 10)
        {
            try
            {
                if (latitude < -90 || latitude > 90)
                {
                    return BadRequest("Invalid latitude. Must be between -90 and 90");
                }

                if (longitude < -180 || longitude > 180)
                {
                    return BadRequest("Invalid longitude. Must be between -180 and 180");
                }

                if (radius <= 0 || radius > 100)
                {
                    return BadRequest("Invalid radius. Must be between 0 and 100 kilometers");
                }

                var nearbyStations = await _stationService.FindNearbyStationsAsync(latitude, longitude, radius);
                var nearbyStationResponses = nearbyStations.Select(ns => new NearbyStationResponse
                {
                    Station = MapToStationResponse(ns.Station),
                    DistanceKm = ns.DistanceKm
                }).ToList();

                return Ok(new
                {
                    success = true,
                    message = $"Found {nearbyStationResponses.Count} nearby charging stations",
                    searchCriteria = new
                    {
                        latitude,
                        longitude,
                        radiusKm = radius
                    },
                    count = nearbyStationResponses.Count,
                    data = nearbyStationResponses
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error while searching nearby stations",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Get station availability with current booking status
        /// </summary>
        /// <param name="stationId">Station ID</param>
        /// <returns>Station availability details</returns>
        [HttpGet("{stationId}/availability")]
        [AllowAnonymous]
        public async Task<IActionResult> GetStationAvailability(string stationId)
        {
            try
            {
                var station = await _stationService.GetStationByIdAsync(stationId);
                if (station == null)
                {
                    return NotFound(new { success = false, message = "Charging station not found" });
                }

                // Get current bookings for this station
                var stationBookings = await _bookingService.GetStationBookingsAsync(stationId);
                var activeBookings = stationBookings.Where(b =>
                    b.Status == "Approved" || b.Status == "Confirmed").ToList();

                var slotAvailability = station.Slots.Select(slot =>
                {
                    var currentBooking = activeBookings.FirstOrDefault(b =>
                        b.SlotNumber == slot.SlotNumber &&
                        b.ReservationDateTime <= DateTime.UtcNow &&
                        b.ReservationDateTime.AddHours(b.Duration) > DateTime.UtcNow);

                    var nextBooking = activeBookings
                        .Where(b => b.SlotNumber == slot.SlotNumber && b.ReservationDateTime > DateTime.UtcNow)
                        .OrderBy(b => b.ReservationDateTime)
                        .FirstOrDefault();

                    return new SlotAvailabilityResponse
                    {
                        SlotNumber = slot.SlotNumber,
                        PowerRating = slot.PowerRating,
                        ConnectorType = slot.ConnectorType,
                        IsAvailable = slot.IsAvailable,
                        IsCurrentlyOccupied = currentBooking != null,
                        CurrentBookingId = currentBooking?.BookingId,
                        NextBookingTime = nextBooking?.ReservationDateTime,
                        NextBookingId = nextBooking?.BookingId
                    };
                }).ToList();

                return Ok(new
                {
                    success = true,
                    message = "Station availability retrieved successfully",
                    data = new StationAvailabilityResponse
                    {
                        StationId = station.StationId,
                        StationName = station.Name,
                        Location = station.Location,
                        TotalSlots = station.Slots.Count,
                        AvailableSlots = slotAvailability.Count(sa => sa.IsAvailable && !sa.IsCurrentlyOccupied),
                        OccupiedSlots = slotAvailability.Count(sa => sa.IsCurrentlyOccupied),
                        SlotDetails = slotAvailability
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error while retrieving station availability",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Update slot availability (StationOperator only)
        /// </summary>
        /// <param name="stationId">Station ID</param>
        /// <param name="slotNumber">Slot number</param>
        /// <param name="request">Availability update request</param>
        /// <returns>Update confirmation</returns>
        [HttpPatch("{stationId}/slots/{slotNumber}/availability")]
        [Authorize(Roles = "StationOperator")]
        public async Task<IActionResult> UpdateSlotAvailability(
            string stationId,
            int slotNumber,
            [FromBody] UpdateSlotAvailabilityRequest request)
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

                // Check if station exists and belongs to operator
                var station = await _stationService.GetStationByIdAsync(stationId);
                if (station == null)
                {
                    return NotFound(new { success = false, message = "Charging station not found" });
                }

                if (station.OperatorId != operatorId)
                {
                    return Forbid("You can only update your own stations");
                }

                var result = await _stationService.UpdateSlotAvailabilityAsync(stationId, slotNumber, request.IsAvailable);

                if (!result)
                {
                    return NotFound(new { success = false, message = "Slot not found" });
                }

                return Ok(new
                {
                    success = true,
                    message = $"Slot {slotNumber} availability updated to {(request.IsAvailable ? "available" : "unavailable")}"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error during slot availability update",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Get stations managed by current operator (StationOperator only)
        /// </summary>
        /// <returns>List of operator's stations</returns>
        [HttpGet("operator/stations")]
        [Authorize(Roles = "StationOperator")]
        public async Task<IActionResult> GetOperatorStations()
        {
            try
            {
                var operatorId = User.FindFirst(ClaimTypes.Name)?.Value;
                if (string.IsNullOrEmpty(operatorId))
                {
                    return BadRequest("Operator ID not found in token");
                }

                var allStations = await _stationService.GetAllStationsAsync();
                var operatorStations = allStations.Where(s => s.OperatorId == operatorId).ToList();
                var stationResponses = operatorStations.Select(MapToStationResponse).ToList();

                return Ok(new
                {
                    success = true,
                    message = "Operator stations retrieved successfully",
                    count = stationResponses.Count,
                    data = stationResponses
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error while retrieving operator stations",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Get all station operators (for dropdown)
        /// </summary>
        [HttpGet("operators")]
        [Authorize(Roles = "Backoffice")]
        public async Task<IActionResult> GetAllOperators()
        {
            try
            {
                var operators = await _stationService.GetAllOperatorsAsync();

                var response = operators.Select(op => new OperatorDropdownResponse
                {
                    OperatorId = op.OperatorId,
                    Name = op.Name
                }).ToList();

                return Ok(new
                {
                    success = true,
                    message = "Station operators retrieved successfully",
                    count = response.Count,
                    data = response
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error while retrieving operators",
                    error = ex.Message
                });
            }
        }


        /// <summary>
        /// Get station statistics (StationOperator only)
        /// </summary>
        /// <param name="stationId">Station ID</param>
        /// <param name="days">Number of days for statistics (default: 30)</param>
        /// <returns>Station usage statistics</returns>
        [HttpGet("{stationId}/statistics")]
        [Authorize(Roles = "StationOperator")]
        public async Task<IActionResult> GetStationStatistics(string stationId, [FromQuery] int days = 30)
        {
            try
            {
                var operatorId = User.FindFirst(ClaimTypes.Name)?.Value;
                if (string.IsNullOrEmpty(operatorId))
                {
                    return BadRequest("Operator ID not found in token");
                }

                var station = await _stationService.GetStationByIdAsync(stationId);
                if (station == null)
                {
                    return NotFound(new { success = false, message = "Charging station not found" });
                }

                if (station.OperatorId != operatorId)
                {
                    return Forbid("You can only view statistics for your own stations");
                }

                var allBookings = await _bookingService.GetStationBookingsAsync(stationId);
                var fromDate = DateTime.UtcNow.AddDays(-days);
                var recentBookings = allBookings.Where(b => b.CreatedAt >= fromDate).ToList();
                var completedBookings = recentBookings.Where(b => b.Status == "Completed").ToList();

                var statistics = new StationStatisticsResponse
                {
                    StationId = stationId,
                    StationName = station.Name,
                    PeriodDays = days,
                    TotalBookings = recentBookings.Count,
                    CompletedSessions = completedBookings.Count,
                    PendingBookings = recentBookings.Count(b => b.Status == "Pending"),
                    ApprovedBookings = recentBookings.Count(b => b.Status == "Approved"),
                    CancelledBookings = recentBookings.Count(b => b.Status == "Cancelled"),
                    TotalEnergyDispensed = Math.Round(completedBookings.Sum(b => b.EnergyConsumed ?? 0), 2),
                    TotalRevenue = Math.Round(completedBookings.Sum(b => b.Cost ?? 0), 2),
                    AverageSessionDuration = completedBookings.Count > 0
                        ? Math.Round(completedBookings.Average(b => b.Duration), 2)
                        : 0,
                    AverageEnergyPerSession = completedBookings.Count > 0
                        ? Math.Round(completedBookings.Average(b => b.EnergyConsumed ?? 0), 2)
                        : 0,
                    UtilizationRate = CalculateUtilizationRate(completedBookings, station.Slots.Count, days)
                };

                return Ok(new
                {
                    success = true,
                    message = "Station statistics retrieved successfully",
                    data = statistics
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error while retrieving station statistics",
                    error = ex.Message
                });
            }
        }

        #region Private Helper Methods



        /// <summary>
        /// Map ChargingStation entity to StationResponse DTO
        /// </summary>
        /// <param name="station">ChargingStation entity</param>
        /// <returns>StationResponse DTO</returns>
        private StationResponse MapToStationResponse(ChargingStation station)
        {
            return new StationResponse
            {
                StationId = station.StationId,
                Name = station.Name,
                Location = station.Location,
                Type = station.Type,
                Slots = station.Slots.Select(s => new SlotResponse
                {
                    SlotNumber = s.SlotNumber,
                    IsAvailable = s.IsAvailable,
                    PowerRating = s.PowerRating,
                    ConnectorType = s.ConnectorType
                }).ToList(),
                OperatorId = station.OperatorId,
                IsActive = station.IsActive,
                TotalSlots = station.Slots.Count,
                AvailableSlots = station.Slots.Count(s => s.IsAvailable),
                CreatedAt = station.CreatedAt,
                UpdatedAt = station.UpdatedAt
            };
        }

        /// <summary>
        /// Get all stations for dropdown (ID and Name only)
        /// </summary>
        [HttpGet("dropdown")]
        [Authorize(Roles = "Backoffice")]
        public async Task<IActionResult> GetStationsForDropdown()
        {
            try
            {
                var stations = await _stationService.GetAllStationsAsync();

                var response = stations
                    .Where(s => s.IsActive) // Only get active stations
                    .OrderBy(s => s.Name)   // Sort by name
                    .Select(s => new StationDropdownResponse
                    {
                        StationId = s.StationId,
                        Name = s.Name
                    })
                    .ToList();

                return Ok(new
                {
                    success = true,
                    message = "Stations retrieved successfully for dropdown",
                    count = response.Count,
                    data = response
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error while retrieving stations for dropdown",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Calculate utilization rate for a station
        /// </summary>
        /// <param name="completedBookings">Completed bookings</param>
        /// <param name="totalSlots">Total number of slots</param>
        /// <param name="days">Period in days</param>
        /// <returns>Utilization rate percentage</returns>
        private double CalculateUtilizationRate(List<Booking> completedBookings, int totalSlots, int days)
        {
            if (totalSlots == 0 || days == 0) return 0;

            var totalPossibleHours = totalSlots * days * 24;
            var totalUsedHours = completedBookings.Sum(b => b.Duration);

            return Math.Round((double)totalUsedHours / totalPossibleHours * 100, 2);
        }

        #endregion
    }



}
