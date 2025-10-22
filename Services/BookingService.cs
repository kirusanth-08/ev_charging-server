// Services/BookingService.cs
// Service for handling bookings with 7-day and 12-hour rules
// Includes booking creation, updates, cancellations, approvals, and completions
// QR code generation and validation for booking confirmations


using EVCharging.DTO;
using EVCharging.Models;
using EVCharging.Utils;
using MongoDB.Driver;

namespace EVCharging.Services
{
    public class BookingService
    {
        private readonly IMongoDatabase _database;
        private readonly IMongoCollection<Booking> _bookingsCollection;
        private readonly IMongoCollection<ChargingStation> _stationsCollection;
        private readonly QrCodeHelper _qrCodeHelper;

        public BookingService(IMongoDatabase database, QrCodeHelper qrCodeHelper)
        {
            _database = database;
            _bookingsCollection = _database.GetCollection<Booking>("Bookings");
            _stationsCollection = _database.GetCollection<ChargingStation>("ChargingStations");
            _qrCodeHelper = qrCodeHelper;
        }

        /// <summary>
        /// Create new booking with 7-day rule validation
        /// </summary>
        public async Task<Booking> CreateBookingAsync(string evOwnerNic, CreateBookingRequest request)
        {
            // Validate 7-day rule
            var daysDifference = (request.ReservationDateTime.Date - DateTime.UtcNow.Date).TotalDays;
            if (daysDifference < 0 || daysDifference > 7)
            {
                throw new InvalidOperationException("Reservation date must be within 7 days from today");
            }

            // Validate reservation is not in the past
            if (request.ReservationDateTime <= DateTime.UtcNow.AddHours(1))
            {
                throw new InvalidOperationException("Reservation time must be at least 1 hour in the future");
            }

            // Check if station exists and is active
            var station = await _stationsCollection
                .Find(s => s.StationId == request.StationId && s.IsActive)
                .FirstOrDefaultAsync();

            if (station == null)
            {
                throw new InvalidOperationException("Charging station not found or inactive");
            }

            // Check if slot exists and is available
            var slot = station.Slots.FirstOrDefault(s => s.SlotNumber == request.SlotNumber);
            if (slot == null || !slot.IsAvailable)
            {
                throw new InvalidOperationException("Charging slot not found or unavailable");
            }

            // Check for conflicting bookings using shared helper method
            await ValidateNoConflictingBookings(request.StationId, request.SlotNumber,
                request.ReservationDateTime, request.Duration);

            // Generate unique booking ID
            var bookingId = GenerateBookingId();

            // Create booking
            var booking = new Booking
            {
                BookingId = bookingId,
                EvOwnerNic = evOwnerNic,
                StationId = request.StationId,
                SlotNumber = request.SlotNumber,
                ReservationDateTime = request.ReservationDateTime,
                Duration = request.Duration,
                Status = "Pending",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _bookingsCollection.InsertOneAsync(booking);
            return booking;
        }


        // <summary>
        /// Create new booking by backoffice (on behalf of any EV Owner)
        /// </summary>
        public async Task<Booking> CreateBookingByBackofficeAsync(BackofficeCreateBookingRequest request)
        {
            // Validate EV Owner NIC is provided
            if (string.IsNullOrWhiteSpace(request.EvOwnerNic))
            {
                throw new InvalidOperationException("EV Owner NIC is required");
            }

            // Validate 7-day rule: reservation must be within 7 days from today
            var daysDifference = (request.ReservationDateTime.Date - DateTime.UtcNow.Date).TotalDays;
            if (daysDifference < 0 || daysDifference > 7)
            {
                throw new InvalidOperationException("Reservation date must be within 7 days from today");
            }

            // Validate reservation is not in the past (with 1-hour buffer)
            if (request.ReservationDateTime <= DateTime.UtcNow.AddHours(1))
            {
                throw new InvalidOperationException("Reservation time must be at least 1 hour in the future");
            }

            // Check if station exists and is active
            var station = await _stationsCollection
                .Find(s => s.StationId == request.StationId && s.IsActive)
                .FirstOrDefaultAsync();

            if (station == null)
            {
                throw new InvalidOperationException("Charging station not found or inactive");
            }

            // Check if slot exists and is available
            var slot = station.Slots.FirstOrDefault(s => s.SlotNumber == request.SlotNumber);
            if (slot == null || !slot.IsAvailable)
            {
                throw new InvalidOperationException("Charging slot not found or unavailable");
            }

            // Check for conflicting bookings
            await ValidateNoConflictingBookings(request.StationId, request.SlotNumber,
                request.ReservationDateTime, request.Duration);

            // Generate unique booking ID
            var bookingId = GenerateBookingId();

            // Create booking
            var booking = new Booking
            {
                BookingId = bookingId,
                EvOwnerNic = request.EvOwnerNic,
                StationId = request.StationId,
                SlotNumber = request.SlotNumber,
                ReservationDateTime = request.ReservationDateTime,
                Duration = request.Duration,
                Status = "Pending",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _bookingsCollection.InsertOneAsync(booking);
            return booking;
        }




        /// <summary>
        /// Update booking with 12-hour rule validation
        /// </summary>
        /// <param name="bookingId">Booking ID</param>
        /// <param name="evOwnerNic">EV Owner NIC (for authorization)</param>
        /// <param name="request">Updated booking details</param>
        /// <returns>Updated booking</returns>
        public async Task<Booking?> UpdateBookingAsync(string bookingId, string evOwnerNic, UpdateBookingRequest request)
        {
            var booking = await _bookingsCollection
                .Find(b => b.BookingId == bookingId && b.EvOwnerNic == evOwnerNic)
                .FirstOrDefaultAsync();

            if (booking == null)
            {
                return null;
            }

            // Validate 12-hour rule: can only modify at least 12 hours before reservation
            var hoursUntilReservation = (booking.ReservationDateTime - DateTime.UtcNow).TotalHours;
            if (hoursUntilReservation < 12)
            {
                throw new InvalidOperationException("Cannot modify booking less than 12 hours before reservation time");
            }

            // Check if booking can be modified (only Pending or Approved status)
            if (booking.Status != "Pending" && booking.Status != "Approved")
            {
                throw new InvalidOperationException($"Cannot modify booking with status: {booking.Status}");
            }

            // Prepare update definition
            var updateBuilder = Builders<Booking>.Update.Set(b => b.UpdatedAt, DateTime.UtcNow);

            // Update reservation time if provided
            if (request.ReservationDateTime.HasValue)
            {
                // Validate new reservation time (7-day rule and future time)
                var daysDifference = (request.ReservationDateTime.Value.Date - DateTime.UtcNow.Date).TotalDays;
                if (daysDifference < 0 || daysDifference > 7)
                {
                    throw new InvalidOperationException("New reservation date must be within 7 days from today");
                }

                if (request.ReservationDateTime.Value <= DateTime.UtcNow.AddHours(1))
                {
                    throw new InvalidOperationException("New reservation time must be at least 1 hour in the future");
                }

                updateBuilder = updateBuilder.Set(b => b.ReservationDateTime, request.ReservationDateTime.Value);
            }

            // Update duration if provided
            if (request.Duration.HasValue)
            {
                updateBuilder = updateBuilder.Set(b => b.Duration, request.Duration.Value);
            }

            // Reset approval status if booking was previously approved
            if (booking.Status == "Approved")
            {
                updateBuilder = updateBuilder
                    .Set(b => b.Status, "Pending")
                    .Set(b => b.QrCode, (string?)null)
                    .Set(b => b.ApprovedBy, (string?)null)
                    .Set(b => b.ApprovedAt, (DateTime?)null);
            }

            await _bookingsCollection.UpdateOneAsync(
                b => b.BookingId == bookingId,
                updateBuilder
            );

            return await _bookingsCollection
                .Find(b => b.BookingId == bookingId)
                .FirstOrDefaultAsync();
        }

        /// <summary>
        /// Cancel booking with 12-hour rule validation
        /// </summary>
        /// <param name="bookingId">Booking ID</param>
        /// <param name="evOwnerNic">EV Owner NIC (for authorization)</param>
        /// <param name="cancelReason">Reason for cancellation</param>
        /// <returns>True if cancelled successfully</returns>
        public async Task<bool> CancelBookingAsync(string bookingId, string evOwnerNic, string? cancelReason = null)
        {
            var booking = await _bookingsCollection
                .Find(b => b.BookingId == bookingId && b.EvOwnerNic == evOwnerNic)
                .FirstOrDefaultAsync();

            if (booking == null)
            {
                return false;
            }

            // Validate 12-hour rule: can only cancel at least 12 hours before reservation
            var hoursUntilReservation = (booking.ReservationDateTime - DateTime.UtcNow).TotalHours;
            if (hoursUntilReservation < 12)
            {
                throw new InvalidOperationException("Cannot cancel booking less than 12 hours before reservation time");
            }

            // Check if booking can be cancelled
            if (booking.Status == "Cancelled" || booking.Status == "Completed")
            {
                throw new InvalidOperationException($"Cannot cancel booking with status: {booking.Status}");
            }

            var updateDefinition = Builders<Booking>.Update
                .Set(b => b.Status, "Cancelled")
                .Set(b => b.CancelReason, cancelReason ?? "Cancelled by user")
                .Set(b => b.CancelledAt, DateTime.UtcNow)
                .Set(b => b.UpdatedAt, DateTime.UtcNow);

            var result = await _bookingsCollection.UpdateOneAsync(
                b => b.BookingId == bookingId,
                updateDefinition
            );

            return result.ModifiedCount > 0;
        }

        /// <summary>
        /// Update booking by backoffice (bypasses ownership check, enforces 12-hour rule)
        /// </summary>
        public async Task<Booking?> UpdateBookingByBackofficeAsync(string bookingId, UpdateBookingRequest request)
        {
            var booking = await _bookingsCollection
                .Find(b => b.BookingId == bookingId)
                .FirstOrDefaultAsync();

            if (booking == null)
            {
                return null;
            }

            // Validate 12-hour rule: can only modify at least 12 hours before reservation
            var hoursUntilReservation = (booking.ReservationDateTime - DateTime.UtcNow).TotalHours;
            if (hoursUntilReservation < 12)
            {
                throw new InvalidOperationException("Cannot modify booking less than 12 hours before reservation time");
            }

            // Check if booking can be modified
            if (booking.Status != "Pending" && booking.Status != "Approved")
            {
                throw new InvalidOperationException($"Cannot modify booking with status: {booking.Status}");
            }

            // Prepare update definition
            var updateBuilder = Builders<Booking>.Update.Set(b => b.UpdatedAt, DateTime.UtcNow);

            // Update reservation time if provided
            if (request.ReservationDateTime.HasValue)
            {
                // Validate new reservation time (7-day rule and future time)
                var daysDifference = (request.ReservationDateTime.Value.Date - DateTime.UtcNow.Date).TotalDays;
                if (daysDifference < 0 || daysDifference > 7)
                {
                    throw new InvalidOperationException("New reservation date must be within 7 days from today");
                }

                if (request.ReservationDateTime.Value <= DateTime.UtcNow.AddHours(1))
                {
                    throw new InvalidOperationException("New reservation time must be at least 1 hour in the future");
                }

                updateBuilder = updateBuilder.Set(b => b.ReservationDateTime, request.ReservationDateTime.Value);
            }

            // Update duration if provided
            if (request.Duration.HasValue)
            {
                updateBuilder = updateBuilder.Set(b => b.Duration, request.Duration.Value);
            }

            // Reset approval status if booking was previously approved
            if (booking.Status == "Approved")
            {
                updateBuilder = updateBuilder
                    .Set(b => b.Status, "Pending")
                    .Set(b => b.QrCode, (string?)null)
                    .Set(b => b.ApprovedBy, (string?)null)
                    .Set(b => b.ApprovedAt, (DateTime?)null);
            }

            await _bookingsCollection.UpdateOneAsync(
                b => b.BookingId == bookingId,
                updateBuilder
            );

            return await _bookingsCollection
                .Find(b => b.BookingId == bookingId)
                .FirstOrDefaultAsync();
        }

        /// <summary>
        /// Cancel booking by backoffice (bypasses ownership check, enforces 12-hour rule)
        /// </summary>
        public async Task<bool> CancelBookingByBackofficeAsync(string bookingId, string? cancelReason = null)
        {
            var booking = await _bookingsCollection
                .Find(b => b.BookingId == bookingId)
                .FirstOrDefaultAsync();

            if (booking == null)
            {
                return false;
            }

            // Validate 12-hour rule: can only cancel at least 12 hours before reservation
            var hoursUntilReservation = (booking.ReservationDateTime - DateTime.UtcNow).TotalHours;
            if (hoursUntilReservation < 12)
            {
                throw new InvalidOperationException("Cannot cancel booking less than 12 hours before reservation time");
            }

            // Check if booking can be cancelled
            if (booking.Status == "Cancelled" || booking.Status == "Completed")
            {
                throw new InvalidOperationException($"Cannot cancel booking with status: {booking.Status}");
            }

            var updateDefinition = Builders<Booking>.Update
                .Set(b => b.Status, "Cancelled")
                .Set(b => b.CancelReason, cancelReason ?? "Cancelled by backoffice")
                .Set(b => b.CancelledAt, DateTime.UtcNow)
                .Set(b => b.UpdatedAt, DateTime.UtcNow);

            var result = await _bookingsCollection.UpdateOneAsync(
                b => b.BookingId == bookingId,
                updateDefinition
            );

            return result.ModifiedCount > 0;
        }

        /// <summary>
        /// Approve booking and generate QR code (Station Operator only)
        /// </summary>
        /// <param name="bookingId">Booking ID</param>
        /// <param name="operatorId">Station Operator ID</param>
        /// <returns>Updated booking with QR code</returns>
        public async Task<Booking?> ApproveBookingAsync(string bookingId, string operatorId)
        {
            var booking = await _bookingsCollection
                .Find(b => b.BookingId == bookingId && b.Status == "Pending")
                .FirstOrDefaultAsync();

            if (booking == null)
            {
                return null;
            }

            // Generate QR code
            var qrCode = _qrCodeHelper.GenerateQrCode(booking);

            var updateDefinition = Builders<Booking>.Update
                .Set(b => b.Status, "Approved")
                .Set(b => b.QrCode, qrCode)
                .Set(b => b.ApprovedBy, operatorId)
                .Set(b => b.ApprovedAt, DateTime.UtcNow)
                .Set(b => b.UpdatedAt, DateTime.UtcNow);

            await _bookingsCollection.UpdateOneAsync(
                b => b.BookingId == bookingId,
                updateDefinition
            );

            return await _bookingsCollection
                .Find(b => b.BookingId == bookingId)
                .FirstOrDefaultAsync();
        }

        /// <summary>
        /// Confirm booking arrival via QR code scan
        /// </summary>
        /// <param name="qrCodeString">QR code data</param>
        /// <param name="operatorId">Station Operator ID</param>
        /// <returns>Booking confirmation result</returns>
        public async Task<Booking?> ConfirmBookingArrivalAsync(string qrCodeString, string operatorId)
        {
            // Verify QR code
            var qrData = _qrCodeHelper.VerifyQrCode(qrCodeString);
            if (qrData == null)
            {
                throw new InvalidOperationException("Invalid or expired QR code");
            }

            // Check if QR code is valid for current time
            if (!_qrCodeHelper.IsQrCodeValidForTime(qrData))
            {
                throw new InvalidOperationException("QR code is not valid for current time. Please arrive within 15 minutes before to 30 minutes after your reservation time.");
            }

            // Find the booking
            var booking = await _bookingsCollection
                .Find(b => b.BookingId == qrData.BookingId && b.Status == "Approved")
                .FirstOrDefaultAsync();

            if (booking == null)
            {
                throw new InvalidOperationException("Booking not found or not approved");
            }

            // Confirm arrival
            var updateDefinition = Builders<Booking>.Update
                .Set(b => b.Status, "Confirmed")
                .Set(b => b.ConfirmedAt, DateTime.UtcNow)
                .Set(b => b.UpdatedAt, DateTime.UtcNow);

            await _bookingsCollection.UpdateOneAsync(
                b => b.BookingId == booking.BookingId,
                updateDefinition
            );

            return await _bookingsCollection
                .Find(b => b.BookingId == booking.BookingId)
                .FirstOrDefaultAsync();
        }

        /// <summary>
        /// Complete charging session
        /// </summary>
        /// <param name="bookingId">Booking ID</param>
        /// <param name="operatorId">Station Operator ID</param>
        /// <param name="energyConsumed">Energy consumed in kWh</param>
        /// <param name="cost">Charging cost</param>
        /// <returns>Completed booking</returns>
        public async Task<Booking?> CompleteBookingAsync(string bookingId, string operatorId, double energyConsumed, decimal cost)
        {
            var booking = await _bookingsCollection
                .Find(b => b.BookingId == bookingId && b.Status == "Confirmed")
                .FirstOrDefaultAsync();

            if (booking == null)
            {
                return null;
            }

            var updateDefinition = Builders<Booking>.Update
                .Set(b => b.Status, "Completed")
                .Set(b => b.EnergyConsumed, energyConsumed)
                .Set(b => b.Cost, cost)
                .Set(b => b.CompletedAt, DateTime.UtcNow)
                .Set(b => b.UpdatedAt, DateTime.UtcNow);

            await _bookingsCollection.UpdateOneAsync(
                b => b.BookingId == bookingId,
                updateDefinition
            );

            return await _bookingsCollection
                .Find(b => b.BookingId == bookingId)
                .FirstOrDefaultAsync();
        }

        /// <summary>
        /// Get bookings by status for specific EV Owner
        /// </summary>
        /// <param name="evOwnerNic">EV Owner NIC</param>
        /// <param name="status">Booking status filter</param>
        /// <returns>List of bookings</returns>
        public async Task<List<Booking>> GetBookingsByStatusAsync(string evOwnerNic, string status)
        {
            return await _bookingsCollection
                .Find(b => b.EvOwnerNic == evOwnerNic && b.Status == status)
                .SortByDescending(b => b.CreatedAt)
                .ToListAsync();
        }

        /// <summary>
        /// Get pending bookings count for EV Owner
        /// </summary>
        /// <param name="evOwnerNic">EV Owner NIC</param>
        /// <returns>Count of pending bookings</returns>
        public async Task<int> GetPendingBookingsCountAsync(string evOwnerNic)
        {
            return (int)await _bookingsCollection
                .CountDocumentsAsync(b => b.EvOwnerNic == evOwnerNic && b.Status == "Pending");
        }

        /// <summary>
        /// Get approved upcoming bookings count for EV Owner
        /// </summary>
        /// <param name="evOwnerNic">EV Owner NIC</param>
        /// <returns>Count of approved upcoming bookings</returns>
        public async Task<int> GetApprovedUpcomingBookingsCountAsync(string evOwnerNic)
        {
            var currentTime = DateTime.UtcNow;
            return (int)await _bookingsCollection
                .CountDocumentsAsync(b => b.EvOwnerNic == evOwnerNic &&
                                         b.Status == "Approved" &&
                                         b.ReservationDateTime > currentTime);
        }

        /// <summary>
        /// Get upcoming bookings for EV Owner
        /// </summary>
        /// <param name="evOwnerNic">EV Owner NIC</param>
        /// <returns>List of upcoming bookings</returns>
        public async Task<List<Booking>> GetUpcomingBookingsAsync(string evOwnerNic)
        {
            var currentTime = DateTime.UtcNow;
            return await _bookingsCollection
                .Find(b => b.EvOwnerNic == evOwnerNic &&
                          (b.Status == "Approved" || b.Status == "Confirmed") &&
                          b.ReservationDateTime > currentTime)
                .SortBy(b => b.ReservationDateTime)
                .ToListAsync();
        }

        /// <summary>
        /// Get charging history for EV Owner
        /// </summary>
        /// <param name="evOwnerNic">EV Owner NIC</param>
        /// <returns>List of completed bookings</returns>
        public async Task<List<Booking>> GetChargingHistoryAsync(string evOwnerNic)
        {
            return await _bookingsCollection
                .Find(b => b.EvOwnerNic == evOwnerNic && b.Status == "Completed")
                .SortByDescending(b => b.CompletedAt)
                .ToListAsync();
        }

        /// <summary>
        /// Get all bookings for station operator
        /// </summary>
        /// <param name="stationId">Station ID</param>
        /// <returns>List of bookings for the station</returns>
        public async Task<List<Booking>> GetStationBookingsAsync(string stationId)
        {
            return await _bookingsCollection
                .Find(b => b.StationId == stationId)
                .SortByDescending(b => b.CreatedAt)
                .ToListAsync();
        }

        /// <summary>
        /// Generate unique booking ID
        /// </summary>
        /// <returns>Unique booking ID</returns>
        private string GenerateBookingId()
        {
            var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
            var random = new Random().Next(1000, 9999);
            return $"BK{timestamp}{random}";
        }


        /// <summary>
        /// Validate no conflicting bookings exist for the given time slot
        /// </summary>
        private async Task ValidateNoConflictingBookings(string stationId, int slotNumber,
            DateTime reservationDateTime, int duration)
        {
            var endTime = reservationDateTime.AddHours(duration);
            var conflictingBooking = await _bookingsCollection
                .Find(b => b.StationId == stationId &&
                          b.SlotNumber == slotNumber &&
                          b.Status != "Cancelled" &&
                          b.Status != "Completed" &&
                          ((b.ReservationDateTime <= reservationDateTime &&
                            b.ReservationDateTime.AddHours(b.Duration) > reservationDateTime) ||
                           (b.ReservationDateTime < endTime &&
                            b.ReservationDateTime >= reservationDateTime)))
                .FirstOrDefaultAsync();

            if (conflictingBooking != null)
            {
                throw new InvalidOperationException("Time slot is already booked");
            }
        }

        /// <summary>
        /// Get filtered bookings based on provided filter definition
        /// </summary>
        /// <param name="filter">MongoDB filter definition</param>
        /// <returns>List of filtered bookings</returns>
        public async Task<List<Booking>> GetFilteredBookingsAsync(FilterDefinition<Booking> filter)
        {
            return await _bookingsCollection
                .Find(filter)
                .SortByDescending(b => b.CreatedAt)
                .ToListAsync();
        }
    }
}
