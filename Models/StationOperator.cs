// Models/StationOperator.cs
// Model representing a station operator
// Includes personal details, assigned stations, and status

using System.ComponentModel.DataAnnotations;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace EVCharging.Models
{
    public class StationOperator
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("operatorId")]
        [Required]
        public string OperatorId { get; set; } = string.Empty;

        [BsonElement("name")]
        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [BsonElement("email")]
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [BsonElement("phoneNumber")]
        [Required]
        public string PhoneNumber { get; set; } = string.Empty;

        [BsonElement("assignedStations")]
        public List<string> AssignedStations { get; set; } = new List<string>();

        [BsonElement("isActive")]
        public bool IsActive { get; set; } = true;

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
