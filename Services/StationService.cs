// Services/StationService.cs
// Service for managing charging stations and operators
// Handles station creation, updates, deactivation, and nearby station searches

using EVCharging.Models;
using MongoDB.Driver;

namespace EVCharging.Services
{
    public class StationService
    {
        private readonly IMongoCollection<StationOperator> _operatorsCollection;
        private readonly IMongoDatabase _database;
        private readonly IMongoCollection<ChargingStation> _stationsCollection;
        private readonly IMongoCollection<Booking> _bookingsCollection;

        public StationService(IMongoDatabase database)
        {
            _database = database;
            _stationsCollection = _database.GetCollection<ChargingStation>("ChargingStations");
            _bookingsCollection = _database.GetCollection<Booking>("Bookings");
            _operatorsCollection = database.GetCollection<StationOperator>("StationOperators");
        }

        /// <summary>
        /// Create new charging station
        /// </summary>
        /// <param name="station">Station details</param>
        /// <returns>Created station</returns>
        public async Task<ChargingStation> CreateStationAsync(ChargingStation station)
        {
            // Generate unique station ID if not provided
            if (string.IsNullOrEmpty(station.StationId))
            {
                station.StationId = GenerateStationId();
            }

            // Check if station ID already exists
            var existingStation = await _stationsCollection
                .Find(s => s.StationId == station.StationId)
                .FirstOrDefaultAsync();

            if (existingStation != null)
            {
                throw new InvalidOperationException("Station ID already exists");
            }

            station.CreatedAt = DateTime.UtcNow;
            station.UpdatedAt = DateTime.UtcNow;

            await _stationsCollection.InsertOneAsync(station);
            return station;
        }

        /// <summary>
        /// Get all active charging stations
        /// </summary>
        /// <returns>List of active stations</returns>
        public async Task<List<ChargingStation>> GetAllStationsAsync()
        {
            return await _stationsCollection
                .Find(s => true)
                .SortBy(s => s.Name)
                .ToListAsync();
        }

        /// <summary>
        /// Get charging station by ID
        /// </summary>
        /// <param name="stationId">Station ID</param>
        /// <returns>Station details</returns>
        public async Task<ChargingStation?> GetStationByIdAsync(string stationId)
        {
            return await _stationsCollection
                .Find(s => s.StationId == stationId)
                .FirstOrDefaultAsync();
        }

        /// <summary>
        /// Update charging station details
        /// </summary>
        /// <param name="stationId">Station ID</param>
        /// <param name="updatedStation">Updated station data</param>
        /// <returns>Updated station</returns>
        public async Task<ChargingStation?> UpdateStationAsync(string stationId, ChargingStation updatedStation)
        {
            var existingStation = await GetStationByIdAsync(stationId);
            if (existingStation == null)
            {
                return null;
            }

            var updateDefinition = Builders<ChargingStation>.Update
                .Set(s => s.Name, updatedStation.Name)
                .Set(s => s.Location, updatedStation.Location)
                .Set(s => s.Type, updatedStation.Type)
                .Set(s => s.Slots, updatedStation.Slots)
                .Set(s => s.OperatorId, updatedStation.OperatorId)
                .Set(s => s.UpdatedAt, DateTime.UtcNow);

            await _stationsCollection.UpdateOneAsync(
                s => s.StationId == stationId,
                updateDefinition
            );

            return await GetStationByIdAsync(stationId);
        }

        /// <summary>
        /// Deactivate charging station (only if no active bookings)
        /// </summary>
        /// <param name="stationId">Station ID</param>
        /// <returns>True if deactivated successfully</returns>
        public async Task<bool> DeactivateStationAsync(string stationId)
        {
            // Check for active bookings
            var activeBookingsCount = await _bookingsCollection
                .CountDocumentsAsync(b => b.StationId == stationId &&
                                         (b.Status == "Pending" || b.Status == "Approved" || b.Status == "Confirmed"));

            if (activeBookingsCount > 0)
            {
                throw new InvalidOperationException("Cannot deactivate station with active bookings");
            }

            var updateDefinition = Builders<ChargingStation>.Update
                .Set(s => s.IsActive, false)
                .Set(s => s.UpdatedAt, DateTime.UtcNow);

            var result = await _stationsCollection.UpdateOneAsync(
                s => s.StationId == stationId,
                updateDefinition
            );

            return result.ModifiedCount > 0;
        }

        /// <summary>
        /// Find nearby charging stations using Haversine formula
        /// </summary>
        /// <param name="latitude">Current latitude</param>
        /// <param name="longitude">Current longitude</param>
        /// <param name="radiusKm">Search radius in kilometers</param>
        /// <returns>List of nearby stations with distance</returns>
        public async Task<List<NearbyStation>> FindNearbyStationsAsync(double latitude, double longitude, double radiusKm = 10)
        {
            var allStations = await _stationsCollection
                .Find(s => s.IsActive)
                .ToListAsync();

            var nearbyStations = new List<NearbyStation>();

            foreach (var station in allStations)
            {
                var distance = CalculateDistance(latitude, longitude, station.Location.Latitude, station.Location.Longitude);

                if (distance <= radiusKm)
                {
                    nearbyStations.Add(new NearbyStation
                    {
                        Station = station,
                        DistanceKm = Math.Round(distance, 2)
                    });
                }
            }

            return nearbyStations.OrderBy(ns => ns.DistanceKm).ToList();
        }

        /// <summary>
        /// Update slot availability
        /// </summary>
        /// <param name="stationId">Station ID</param>
        /// <param name="slotNumber">Slot number</param>
        /// <param name="isAvailable">Availability status</param>
        /// <returns>True if updated successfully</returns>
        public async Task<bool> UpdateSlotAvailabilityAsync(string stationId, int slotNumber, bool isAvailable)
        {
            var station = await GetStationByIdAsync(stationId);
            if (station == null) return false;

            var slot = station.Slots.FirstOrDefault(s => s.SlotNumber == slotNumber);
            if (slot == null) return false;

            slot.IsAvailable = isAvailable;

            var updateDefinition = Builders<ChargingStation>.Update
                .Set(s => s.Slots, station.Slots)
                .Set(s => s.UpdatedAt, DateTime.UtcNow);

            var result = await _stationsCollection.UpdateOneAsync(
                s => s.StationId == stationId,
                updateDefinition
            );

            return result.ModifiedCount > 0;
        }

        /// <summary>
        /// Calculate distance between two points using Haversine formula
        /// </summary>
        /// <param name="lat1">Latitude 1</param>
        /// <param name="lon1">Longitude 1</param>
        /// <param name="lat2">Latitude 2</param>
        /// <param name="lon2">Longitude 2</param>
        /// <returns>Distance in kilometers</returns>
        private static double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
        {
            const double R = 6371; // Earth's radius in kilometers

            var dLat = ToRadians(lat2 - lat1);
            var dLon = ToRadians(lon2 - lon1);

            var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                   Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                   Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

            var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
            return R * c;
        }

        public async Task<List<StationOperator>> GetAllOperatorsAsync()
        {
            return await _operatorsCollection
                .Find(op => op.IsActive)
                .SortBy(op => op.Name)
                .ToListAsync();
        }

        /// <summary>
        /// Convert degrees to radians
        /// </summary>
        /// <param name="degrees">Degrees</param>
        /// <returns>Radians</returns>
        private static double ToRadians(double degrees)
        {
            return degrees * Math.PI / 180;
        }

        /// <summary>
        /// Generate unique station ID
        /// </summary>
        /// <returns>Unique station ID</returns>
        private string GenerateStationId()
        {
            var timestamp = DateTime.UtcNow.ToString("yyyyMMdd");
            var random = new Random().Next(100, 999);
            return $"ST{timestamp}{random}";
        }
    }

    /// <summary>
    /// Nearby station with distance information
    /// </summary>
    public class NearbyStation
    {
        public ChargingStation Station { get; set; } = new ChargingStation();
        public double DistanceKm { get; set; }
    }

    
}
