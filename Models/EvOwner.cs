// Models/EvOwner.cs
// Model representing an EV Owner
// NIC is used as the unique identifier (username)
// Includes personal and vehicle details, along with status and timestamps
using System.ComponentModel.DataAnnotations;
using MongoDB.Bson.Serialization.Attributes;

namespace EVCharging.Models
{
    public class EvOwner
    {
        [BsonId]
        [BsonElement("nic")]
        [Required]
        [RegularExpression(@"^(\d{9}[vVxX]|\d{12})$", ErrorMessage = "Invalid NIC format")]
        public string NIC { get; set; } = string.Empty;

        [BsonElement("fullName")]
        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [BsonElement("email")]
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [BsonElement("phoneNumber")]
        [Required]
        [RegularExpression(@"^(\+94|0)?[1-9]\d{8}$", ErrorMessage = "Invalid Sri Lankan phone number")]
        public string PhoneNumber { get; set; } = string.Empty;

        [BsonElement("address")]
        [StringLength(200)]
        public string Address { get; set; } = string.Empty;

        [BsonElement("vehicleNumber")]
        [StringLength(20)]
        public string VehicleNumber { get; set; } = string.Empty;

        [BsonElement("vehicleModel")]
        [StringLength(50)]
        public string VehicleModel { get; set; } = string.Empty;

        [BsonElement("isActive")]
        public bool IsActive { get; set; } = true;

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [BsonElement("updatedAt")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        [BsonElement("deactivatedAt")]
        public DateTime? DeactivatedAt { get; set; }
    }
}
