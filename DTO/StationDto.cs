// DTO/StationDto.cs
// Data Transfer Objects for managing charging stations
// Includes requests and responses for station creation, updates, availability, and statistics

using System.ComponentModel.DataAnnotations;
using EVCharging.Models;

namespace EVCharging.DTO
{
    public class StationResponse
    {
        public string StationId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public StationLocation Location { get; set; } = new StationLocation();
        public string Type { get; set; } = string.Empty;
        public List<SlotResponse> Slots { get; set; } = new List<SlotResponse>();
        public string? OperatorId { get; set; }
        public bool IsActive { get; set; }
        public int TotalSlots { get; set; }
        public int AvailableSlots { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class SlotResponse
    {
        public int SlotNumber { get; set; }
        public bool IsAvailable { get; set; }
        public double PowerRating { get; set; }
        public string ConnectorType { get; set; } = string.Empty;
    }

    public class CreateStationRequest
    {
        public string? StationId { get; set; }
        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;
        [Required]
        public StationLocation Location { get; set; } = new StationLocation();
        [Required]
        public string Type { get; set; } = string.Empty;
        [Required]
        public List<ChargingSlot> Slots { get; set; } = new List<ChargingSlot>();

        [Required]
        public string OperatorId { get; set; } = string.Empty;
    }

    public class UpdateStationRequest
    {
        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;
        [Required]
        public StationLocation Location { get; set; } = new StationLocation();
        [Required]
        public string Type { get; set; } = string.Empty;
        [Required]
        public List<ChargingSlot> Slots { get; set; } = new List<ChargingSlot>();
        public string? OperatorId { get; set; }
    }

    public class UpdateSlotAvailabilityRequest
    {
        [Required]
        public bool IsAvailable { get; set; }
    }

    public class NearbyStationResponse
    {
        public StationResponse Station { get; set; } = new StationResponse();
        public double DistanceKm { get; set; }
    }

    public class StationAvailabilityResponse
    {
        public string StationId { get; set; } = string.Empty;
        public string StationName { get; set; } = string.Empty;
        public StationLocation Location { get; set; } = new StationLocation();
        public int TotalSlots { get; set; }
        public int AvailableSlots { get; set; }
        public int OccupiedSlots { get; set; }
        public List<SlotAvailabilityResponse> SlotDetails { get; set; } = new List<SlotAvailabilityResponse>();
    }

    public class SlotAvailabilityResponse
    {
        public int SlotNumber { get; set; }
        public double PowerRating { get; set; }
        public string ConnectorType { get; set; } = string.Empty;
        public bool IsAvailable { get; set; }
        public bool IsCurrentlyOccupied { get; set; }
        public string? CurrentBookingId { get; set; }
        public DateTime? NextBookingTime { get; set; }
        public string? NextBookingId { get; set; }
    }

    public class StationStatisticsResponse
    {
        public string StationId { get; set; } = string.Empty;
        public string StationName { get; set; } = string.Empty;
        public int PeriodDays { get; set; }
        public int TotalBookings { get; set; }
        public int CompletedSessions { get; set; }
        public int PendingBookings { get; set; }
        public int ApprovedBookings { get; set; }
        public int CancelledBookings { get; set; }
        public double TotalEnergyDispensed { get; set; }
        public decimal TotalRevenue { get; set; }
        public double AverageSessionDuration { get; set; }
        public double AverageEnergyPerSession { get; set; }
        public double UtilizationRate { get; set; }
    }

    public class OperatorDropdownResponse
    {
        public string OperatorId { get; set; } = string.Empty; // NIC
        public string Name { get; set; } = string.Empty;
    }

    public class StationDropdownResponse
    {
        public string StationId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }
}
