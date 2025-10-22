// Models/QrCodeData.cs
// Model representing data encoded in a QR code for booking verification

namespace EVCharging.Models
{
    public class QrCodeData
    {
        public string BookingId { get; set; } = string.Empty;
        public string EvOwnerNic { get; set; } = string.Empty;
        public string StationId { get; set; } = string.Empty;
        public int SlotNumber { get; set; }
        public DateTime ReservationDateTime { get; set; }
        public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
        public string Signature { get; set; } = string.Empty; // For verification
    }
}
