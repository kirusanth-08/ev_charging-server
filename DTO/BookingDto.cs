using System.ComponentModel.DataAnnotations;

namespace EVCharging.DTO
{
    public class CreateBookingRequest
    {
        [Required]
        public string StationId { get; set; } = string.Empty;

        [Required]
        [Range(1, 50)]
        public int SlotNumber { get; set; }

        [Required]
        public DateTime ReservationDateTime { get; set; }

        [Range(1, 8)]
        public int Duration { get; set; } = 2; // Default 2 hours

        [StringLength(200)]
        public string? Notes { get; set; }
    }

    public class UpdateBookingRequest
    {
        public DateTime? ReservationDateTime { get; set; }

        [Range(1, 8)]
        public int? Duration { get; set; }

        [StringLength(200)]
        public string? Notes { get; set; }
    }

    public class BookingResponse
    {
        public string BookingId { get; set; } = string.Empty;
        public string EvOwnerNic { get; set; } = string.Empty;
        public string StationId { get; set; } = string.Empty;
        public string StationName { get; set; } = string.Empty;
        public int SlotNumber { get; set; }
        public DateTime ReservationDateTime { get; set; }
        public int Duration { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? QrCode { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public decimal? Cost { get; set; }
    }
}
