// DTO/AuthDto.cs
// Data Transfer Objects for authentication and user management
// Includes login requests/responses and EV Owner registration

using System.ComponentModel.DataAnnotations;

namespace EVCharging.DTO
{
    public class LoginRequest
    {
        [Required]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;
    }

    public class LoginResponse
    {
        public string Token { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
    }

    public class RegisterEvOwnerRequest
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

        [StringLength(200)]
        public string Address { get; set; } = string.Empty;

        [StringLength(20)]
        public string VehicleNumber { get; set; } = string.Empty;

        [StringLength(50)]
        public string VehicleModel { get; set; } = string.Empty;

        [Required]
        [MinLength(6)]
        public string Password { get; set; } = string.Empty;
    }

}
