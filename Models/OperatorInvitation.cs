// Models/OperatorInvitation.cs
// Operator invitation model for tracking invitation tokens

using System.ComponentModel.DataAnnotations;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace EVCharging.Models
{
    /// <summary>
    /// Operator invitation model for tracking invitation tokens
    /// </summary>
    public class OperatorInvitation
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("email")]
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [BsonElement("token")]
        [Required]
        public string Token { get; set; } = string.Empty;

        [BsonElement("isUsed")]
        public bool IsUsed { get; set; } = false;

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [BsonElement("expiresAt")]
        public DateTime ExpiresAt { get; set; }

        [BsonElement("usedAt")]
        public DateTime? UsedAt { get; set; }
    }
}