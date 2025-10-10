// Models/Booking.cs
// Model representing a booking/reservation for a charging station
// Includes details like EV Owner NIC, station ID, slot number, reservation time, status,

using System.ComponentModel.DataAnnotations;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace EVCharging.Models
{
    public class Booking
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("bookingId")]
        [Required]
        public string BookingId { get; set; } = string.Empty;

        [BsonElement("evOwnerNic")]
        [Required]
        public string EvOwnerNic { get; set; } = string.Empty;

        [BsonElement("stationId")]
        [Required]
        public string StationId { get; set; } = string.Empty;

        [BsonElement("slotNumber")]
        [Required]
        public int SlotNumber { get; set; }

        [BsonElement("reservationDateTime")]
        [Required]
        public DateTime ReservationDateTime { get; set; }

        [BsonElement("duration")]
        [Range(1, 8)] // 1-8 hours
        public int Duration { get; set; } = 2; // Default 2 hours

        [BsonElement("status")]
        [Required]
        public string Status { get; set; } = "Pending"; // Pending, Approved, Confirmed, Completed, Cancelled

        [BsonElement("qrCode")]
        public string? QrCode { get; set; }

        [BsonElement("approvedBy")]
        public string? ApprovedBy { get; set; } // Station Operator ID

        [BsonElement("approvedAt")]
        public DateTime? ApprovedAt { get; set; }

        [BsonElement("confirmedAt")]
        public DateTime? ConfirmedAt { get; set; } // When EV owner arrives and scans QR

        [BsonElement("completedAt")]
        public DateTime? CompletedAt { get; set; }

        [BsonElement("cancelledAt")]
        public DateTime? CancelledAt { get; set; }

        [BsonElement("cancelReason")]
        public string? CancelReason { get; set; }

        [BsonElement("energyConsumed")]
        public double? EnergyConsumed { get; set; } // kWh

        [BsonElement("cost")]
        public decimal? Cost { get; set; }

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [BsonElement("updatedAt")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
