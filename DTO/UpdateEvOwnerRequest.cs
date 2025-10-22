// DTO/UpdateEvOwnerRequest.cs
// Data Transfer Objects for updating EV Owner details
// Includes request for updating EV Owner info and a dropdown DTO

using System;
using System.ComponentModel.DataAnnotations;

namespace EVCharging.DTO
{
    public class UpdateEvOwnerRequest
    {
        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [RegularExpression(@"^(\+94|0)?[1-9]\d{8}$", ErrorMessage = "Invalid Sri Lankan phone number")]
        public string PhoneNumber { get; set; } = string.Empty;

        [StringLength(200)]
        public string? Address { get; set; }

        [StringLength(20)]
        public string? VehicleNumber { get; set; }

        [StringLength(50)]
        public string? VehicleModel { get; set; }

        public bool? IsActive { get; set; }  // optional, if you want backoffice to update
    }

    public class EvOwnerDropdownDto
    {
        public string NIC { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
    }

}
