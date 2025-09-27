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
