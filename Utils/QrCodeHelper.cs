using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EVCharging.Models;

namespace EVCharging.Utils
{
    public class QrCodeHelper
    {
        private readonly IConfiguration _configuration;
        private readonly string _secretKey;

        public QrCodeHelper(IConfiguration configuration)
        {
            _configuration = configuration;
            _secretKey = _configuration.GetValue<string>("JwtSettings:SecretKey") ?? "DefaultSecret";
        }

        /// <summary>
        /// Generate QR code data for approved booking
        /// </summary>
        /// <param name="booking">Booking object</param>
        /// <returns>QR code string (Base64 encoded JSON)</returns>
        public string GenerateQrCode(Booking booking)
        {
            var qrData = new QrCodeData
            {
                BookingId = booking.BookingId,
                EvOwnerNic = booking.EvOwnerNic,
                StationId = booking.StationId,
                SlotNumber = booking.SlotNumber,
                ReservationDateTime = booking.ReservationDateTime,
                GeneratedAt = DateTime.UtcNow
            };

            // Generate signature for verification
            qrData.Signature = GenerateSignature(qrData);

            // Convert to JSON and encode as Base64
            var jsonData = JsonSerializer.Serialize(qrData);
            var base64Data = Convert.ToBase64String(Encoding.UTF8.GetBytes(jsonData));

            return base64Data;
        }

        /// <summary>
        /// Verify and decode QR code data
        /// </summary>
        /// <param name="qrCodeString">QR code string (Base64 encoded)</param>
        /// <returns>QR code data if valid, null if invalid</returns>
        public QrCodeData? VerifyQrCode(string qrCodeString)
        {
            try
            {
                // Decode Base64 to JSON
                var jsonBytes = Convert.FromBase64String(qrCodeString);
                var jsonString = Encoding.UTF8.GetString(jsonBytes);

                // Deserialize JSON to QR data object
                var qrData = JsonSerializer.Deserialize<QrCodeData>(jsonString);
                if (qrData == null) return null;

                // Verify signature
                var expectedSignature = GenerateSignature(qrData);
                if (qrData.Signature != expectedSignature)
                {
                    return null; // Invalid signature
                }

                // Check if QR code is not too old (valid for 24 hours)
                if (DateTime.UtcNow.Subtract(qrData.GeneratedAt).TotalHours > 24)
                {
                    return null; // Expired QR code
                }

                return qrData;
            }
            catch
            {
                return null; // Invalid QR code format
            }
        }

        /// <summary>
        /// Generate signature for QR code verification
        /// </summary>
        /// <param name="qrData">QR code data (without signature)</param>
        /// <returns>HMAC-SHA256 signature</returns>
        private string GenerateSignature(QrCodeData qrData)
        {
            // Create string to sign (excluding signature field)
            var dataToSign = $"{qrData.BookingId}|{qrData.EvOwnerNic}|{qrData.StationId}|{qrData.SlotNumber}|{qrData.ReservationDateTime:yyyy-MM-ddTHH:mm:ssZ}|{qrData.GeneratedAt:yyyy-MM-ddTHH:mm:ssZ}";

            // Generate HMAC-SHA256 signature
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_secretKey));
            var hashBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(dataToSign));
            return Convert.ToBase64String(hashBytes);
        }

        /// <summary>
        /// Generate human-readable QR code summary for display
        /// </summary>
        /// <param name="qrData">QR code data</param>
        /// <returns>Formatted string summary</returns>
        public string GetQrCodeSummary(QrCodeData qrData)
        {
            return $"Booking: {qrData.BookingId}\n" +
                   $"EV Owner: {qrData.EvOwnerNic}\n" +
                   $"Station: {qrData.StationId}\n" +
                   $"Slot: {qrData.SlotNumber}\n" +
                   $"Time: {qrData.ReservationDateTime:yyyy-MM-dd HH:mm}\n" +
                   $"Generated: {qrData.GeneratedAt:yyyy-MM-dd HH:mm}";
        }

        /// <summary>
        /// Check if QR code is valid for current time window
        /// </summary>
        /// <param name="qrData">QR code data</param>
        /// <param name="allowedMinutesBefore">Minutes before reservation time to allow access</param>
        /// <param name="allowedMinutesAfter">Minutes after reservation time to allow access</param>
        /// <returns>True if within valid time window</returns>
        public bool IsQrCodeValidForTime(QrCodeData qrData, int allowedMinutesBefore = 15, int allowedMinutesAfter = 30)
        {
            var currentTime = DateTime.UtcNow;
            var reservationTime = qrData.ReservationDateTime;

            var earliestAllowed = reservationTime.AddMinutes(-allowedMinutesBefore);
            var latestAllowed = reservationTime.AddMinutes(allowedMinutesAfter);

            return currentTime >= earliestAllowed && currentTime <= latestAllowed;
        }
    }
}
