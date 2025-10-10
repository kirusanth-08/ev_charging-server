// DTO/DashboardStats.cs
// Data Transfer Object for dashboard statistics
// Includes counts of reservations and lists of upcoming bookings and nearby stations

using EVCharging.Models;

namespace EVCharging.DTO
{
    public class DashboardStats
    {
        public int PendingReservations { get; set; }
        public int ApprovedUpcomingReservations { get; set; }
        public int CompletedBookings { get; set; }
        public List<BookingResponse> UpcomingBookings { get; set; } = new List<BookingResponse>();
        public List<ChargingStation> NearbyStations { get; set; } = new List<ChargingStation>();
    }
}
