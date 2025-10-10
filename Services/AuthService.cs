// Services/AuthService.cs
// Service for handling authentication and JWT token generation
// Supports both regular users and EV owners
// Passwords are hashed using BCrypt

using EVCharging.DTO;
using EVCharging.Models;
using EVCharging.Utils;
using MongoDB.Driver;

namespace EVCharging.Services
{
    public class AuthService
    {
        private readonly IMongoDatabase _database;
        private readonly IMongoCollection<User> _usersCollection;
        private readonly IMongoCollection<EvOwner> _evOwnersCollection;
        private readonly JwtHelper _jwtHelper;

        public AuthService(IMongoDatabase database, JwtHelper jwtHelper)
        {
            _database = database;
            _usersCollection = _database.GetCollection<User>("Users");
            _evOwnersCollection = _database.GetCollection<EvOwner>("EvOwners");
            _jwtHelper = jwtHelper;
        }

        /// <summary>
        /// Authenticate user and generate JWT token
        /// </summary>
        /// <param name="request">Login credentials</param>
        /// <returns>Login response with token or null if failed</returns>
        public async Task<LoginResponse?> LoginAsync(LoginRequest request)
        {
            // First try to find as regular user (StationOperator, Backoffice)
            var user = await _usersCollection
                .Find(u => u.Username == request.Username && u.IsActive)
                .FirstOrDefaultAsync();

            if (user != null && BCrypt.Net.BCrypt.Verify(request.Password, user.Password))
            {
                var token = _jwtHelper.GenerateToken(user);
                return new LoginResponse
                {
                    Token = token,
                    Role = user.Role,
                    Username = user.Username,
                    ExpiresAt = DateTime.UtcNow.AddDays(7)
                };
            }

            // If not found as regular user, try as EV Owner (NIC as username)
            var evOwner = await _evOwnersCollection
                .Find(e => e.NIC == request.Username && e.IsActive)
                .FirstOrDefaultAsync();

            if (evOwner != null)
            {
                // For EV Owners, we'll store password hash in a separate Users collection entry
                var evOwnerUser = await _usersCollection
                    .Find(u => u.Username == evOwner.NIC && u.Role == "EVOwner")
                    .FirstOrDefaultAsync();

                if (evOwnerUser != null && BCrypt.Net.BCrypt.Verify(request.Password, evOwnerUser.Password))
                {
                    var token = _jwtHelper.GenerateTokenForEvOwner(evOwner);
                    return new LoginResponse
                    {
                        Token = token,
                        Role = "EVOwner",
                        Username = evOwner.NIC,
                        ExpiresAt = DateTime.UtcNow.AddDays(7)
                    };
                }
            }

            return null; // Authentication failed
        }

        /// <summary>
        /// Hash password using BCrypt
        /// </summary>
        /// <param name="password">Plain text password</param>
        /// <returns>Hashed password</returns>
        public string HashPassword(string password)
        {
            return BCrypt.Net.BCrypt.HashPassword(password, BCrypt.Net.BCrypt.GenerateSalt(12));
        }

        /// <summary>
        /// Verify password against hash
        /// </summary>
        /// <param name="password">Plain text password</param>
        /// <param name="hash">Password hash</param>
        /// <returns>True if password matches</returns>
        public bool VerifyPassword(string password, string hash)
        {
            return BCrypt.Net.BCrypt.Verify(password, hash);
        }
    }
}
