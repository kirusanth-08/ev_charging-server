using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EVCharging.Models;
using Microsoft.IdentityModel.Tokens;

namespace EVCharging.Utils
{
    public class JwtHelper
    {
        private readonly IConfiguration _configuration;

        public JwtHelper(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        /// <summary>
        /// Generate JWT token for authenticated user
        /// </summary>
        /// <param name="user">User object with role information</param>
        /// <returns>JWT token string</returns>
        public string GenerateToken(User user)
        {
            var jwtKey = _configuration.GetValue<string>("JwtSettings:SecretKey");
            var expirationDays = _configuration.GetValue<int>("JwtSettings:ExpirationDays");

            var key = Encoding.ASCII.GetBytes(jwtKey);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Role, user.Role),
                new Claim("userId", user.Id ?? ""),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.AddDays(expirationDays),
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(key),
                    SecurityAlgorithms.HmacSha256Signature)
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var token = tokenHandler.CreateToken(tokenDescriptor);

            return tokenHandler.WriteToken(token);
        }

        /// <summary>
        /// Generate JWT token specifically for EV Owner (using NIC as identifier)
        /// </summary>
        /// <param name="evOwner">EV Owner object</param>
        /// <returns>JWT token string</returns>
        public string GenerateTokenForEvOwner(EvOwner evOwner)
        {
            var jwtKey = _configuration.GetValue<string>("JwtSettings:SecretKey");
            var expirationDays = _configuration.GetValue<int>("JwtSettings:ExpirationDays");

            var key = Encoding.ASCII.GetBytes(jwtKey);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, evOwner.NIC),
                new Claim(ClaimTypes.Role, "EVOwner"),
                new Claim("nic", evOwner.NIC),
                new Claim("fullName", evOwner.FullName),
                new Claim("email", evOwner.Email),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.AddDays(expirationDays),
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(key),
                    SecurityAlgorithms.HmacSha256Signature)
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var token = tokenHandler.CreateToken(tokenDescriptor);

            return tokenHandler.WriteToken(token);
        }

        /// <summary>
        /// Extract claims from JWT token
        /// </summary>
        /// <param name="token">JWT token string</param>
        /// <returns>ClaimsPrincipal with user information</returns>
        public ClaimsPrincipal? GetClaimsFromToken(string token)
        {
            try
            {
                var jwtKey = _configuration.GetValue<string>("JwtSettings:SecretKey");
                var key = Encoding.ASCII.GetBytes(jwtKey);

                var tokenHandler = new JwtSecurityTokenHandler();
                var validationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = false,
                    ValidateAudience = false,
                    ClockSkew = TimeSpan.Zero
                };

                var principal = tokenHandler.ValidateToken(token, validationParameters, out SecurityToken validatedToken);
                return principal;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Check if token is expired
        /// </summary>
        /// <param name="token">JWT token string</param>
        /// <returns>True if token is expired</returns>
        public bool IsTokenExpired(string token)
        {
            try
            {
                var tokenHandler = new JwtSecurityTokenHandler();
                var jwtToken = tokenHandler.ReadJwtToken(token);

                return jwtToken.ValidTo < DateTime.UtcNow;
            }
            catch
            {
                return true;
            }
        }
    }
}
