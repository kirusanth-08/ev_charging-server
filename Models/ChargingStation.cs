// Models/ChargingStation.cs
// Model representing a charging station
// Includes details like location, type, slots, operator, and status

using System.ComponentModel.DataAnnotations;
using System.Reflection.PortableExecutable;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace EVCharging.Models
{
    public class ChargingStation
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("stationId")]
        [Required]
        [StringLength(20)]
        public string StationId { get; set; } = string.Empty;

        [BsonElement("name")]
        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [BsonElement("location")]
        public StationLocation Location { get; set; } = new StationLocation();

        [BsonElement("type")]
        [Required]
        public string Type { get; set; } = string.Empty; // "AC" or "DC"

        [BsonElement("slots")]
        public List<ChargingSlot> Slots { get; set; } = new List<ChargingSlot>();

        [BsonElement("operatorId")]
        public string? OperatorId { get; set; }

        [BsonElement("isActive")]
        public bool IsActive { get; set; } = true;

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [BsonElement("updatedAt")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    public class StationLocation
    {
        [BsonElement("address")]
        [StringLength(200)]
        public string Address { get; set; } = string.Empty;

        [BsonElement("city")]
        [StringLength(50)]
        public string City { get; set; } = string.Empty;

        [BsonElement("latitude")]
        [Range(-90, 90)]
        public double Latitude { get; set; }

        [BsonElement("longitude")]
        [Range(-180, 180)]
        public double Longitude { get; set; }
    }

    public class ChargingSlot
    {
        [BsonElement("slotNumber")]
        public int SlotNumber { get; set; }

        [BsonElement("isAvailable")]
        public bool IsAvailable { get; set; } = true;

        [BsonElement("powerRating")]
        public double PowerRating { get; set; } // kW

        [BsonElement("connectorType")]
        public string ConnectorType { get; set; } = string.Empty; // "Type2", "CCS", etc.
    }
}
