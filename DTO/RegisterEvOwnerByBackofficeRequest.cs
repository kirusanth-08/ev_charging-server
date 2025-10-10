// DTO/RegisterEvOwnerByBackofficeRequest.cs
// Data Transfer Object for Backoffice to register EV Owners
// Excludes password field as Backoffice does not set passwords

using System;
using System.ComponentModel.DataAnnotations;

namespace EVCharging.DTO
{
    public class RegisterEvOwnerByBackofficeRequest
    {
        [Required]
        [RegularExpression(@"^(\d{9}[vVxX]|\d{12})$", ErrorMessage = "Invalid NIC format")]
        public string NIC { get; set; } = string.Empty;

        [Required]
           [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [RegularExpression(@"^(\+94|0)?[1-9]\d{8}$", ErrorMessage = "Invalid Sri Lankan phone number")]
        public string PhoneNumber { get; set; } = string.Empty;

        public string? Address { get; set; }
        public string? VehicleNumber { get; set; }
        public string? VehicleModel { get; set; }
    }
}