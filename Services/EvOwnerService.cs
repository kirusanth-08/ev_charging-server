using EVCharging.DTO;
using EVCharging.Models;
using MongoDB.Driver;

namespace EVCharging.Services
{
    public class EvOwnerService
    {
        private readonly IMongoDatabase _database;
        private readonly IMongoCollection<EvOwner> _evOwnersCollection;
        private readonly IMongoCollection<User> _usersCollection;
        private readonly AuthService _authService;
        private readonly EmailService _emailService;

        public EvOwnerService(
            IMongoDatabase database,
            AuthService authService,
            EmailService emailService)
        {
            _database = database;
            _evOwnersCollection = _database.GetCollection<EvOwner>("EvOwners");
            _usersCollection = _database.GetCollection<User>("Users");
            _authService = authService;
            _emailService = emailService;
        }

        /// <summary>
        /// Register new EV Owner with account creation and email notification
        /// </summary>
        /// <param name="request">Registration details</param>
        /// <returns>Created EV Owner profile</returns>
        public async Task<EvOwner?> RegisterEvOwnerAsync(RegisterEvOwnerRequest request)
        {
            // Check if NIC already exists
            var existingEvOwner = await _evOwnersCollection
                .Find(e => e.NIC == request.NIC)
                .FirstOrDefaultAsync();

            if (existingEvOwner != null)
            {
                throw new InvalidOperationException("EV Owner with this NIC already exists");
            }

            // Check if email already exists
            var existingEmail = await _evOwnersCollection
                .Find(e => e.Email == request.Email)
                .FirstOrDefaultAsync();

            if (existingEmail != null)
            {
                throw new InvalidOperationException("EV Owner with this email already exists");
            }

            // Store the plain password for email (before hashing)
            var plainPassword = request.Password;

            // Create EV Owner profile
            var evOwner = new EvOwner
            {
                NIC = request.NIC,
                FullName = request.FullName,
                Email = request.Email,
                PhoneNumber = request.PhoneNumber,
                Address = request.Address,
                VehicleNumber = request.VehicleNumber,
                VehicleModel = request.VehicleModel,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            // Create corresponding User entry for authentication
            var userEntry = new User
            {
                Username = request.NIC,
                Password = _authService.HashPassword(request.Password),
                Role = "EVOwner",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            // Insert both documents
            await _evOwnersCollection.InsertOneAsync(evOwner);
            await _usersCollection.InsertOneAsync(userEntry);

            // Send welcome email with credentials
            try
            {
                await _emailService.SendWelcomeEmailAsync(
                    evOwner.Email,
                    evOwner.FullName,
                    evOwner.NIC,
                    plainPassword
                );
            }
            catch (Exception ex)
            {
                // Log email failure but don't fail the registration
                Console.WriteLine($"Warning: Failed to send welcome email to {evOwner.Email}: {ex.Message}");
            }

            return evOwner;
        }

        /// <summary>
        /// Add EV Owner by Backoffice - generates random password & emails it
        /// </summary>
        /// <param name="request">Registration details</param>
        /// <returns>Created EV Owner</returns>
        public async Task<EvOwner?> AddEvOwnerByBackofficeAsync(RegisterEvOwnerByBackofficeRequest request)
        {
            // Check NIC and email duplicates
            var existingEvOwner = await _evOwnersCollection.Find(e => e.NIC == request.NIC).FirstOrDefaultAsync();
            if (existingEvOwner != null)
                throw new InvalidOperationException("EV Owner with this NIC already exists");

            var existingEmail = await _evOwnersCollection.Find(e => e.Email == request.Email).FirstOrDefaultAsync();
            if (existingEmail != null)
                throw new InvalidOperationException("EV Owner with this email already exists");

            // Generate a random password
            var plainPassword = Guid.NewGuid().ToString("N").Substring(0, 8);

            // Create EV Owner profile
            var evOwner = new EvOwner
            {
                NIC = request.NIC,
                FullName = request.FullName,
                Email = request.Email,
                PhoneNumber = request.PhoneNumber,
                Address = request.Address,
                VehicleNumber = request.VehicleNumber,
                VehicleModel = request.VehicleModel,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            // Create corresponding User entry
            var userEntry = new User
            {
                Username = request.NIC,
                Password = _authService.HashPassword(plainPassword),
                Role = "EVOwner",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            await _evOwnersCollection.InsertOneAsync(evOwner);
            await _usersCollection.InsertOneAsync(userEntry);

            // Send credentials via email
            try
            {
                await _emailService.SendWelcomeEmailAsync(
                    evOwner.Email,
                    evOwner.FullName,
                    evOwner.NIC,
                    plainPassword
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Warning: Failed to send credentials email: {ex.Message}");
            }

            return evOwner;
        }


        /// <summary>
        /// Get EV Owner by NIC
        /// </summary>
        /// <param name="nic">National Identity Card number</param>
        /// <returns>EV Owner profile or null if not found</returns>
        public async Task<EvOwner?> GetEvOwnerByNicAsync(string nic)
        {
            return await _evOwnersCollection
                .Find(e => e.NIC == nic)
                .FirstOrDefaultAsync();
        }

        /// <summary>
        /// Update EV Owner profile
        /// </summary>
        /// <param name="nic">National Identity Card number</param>
        /// <param name="updateRequest">Updated profile data</param>
        /// <returns>Updated EV Owner profile</returns>
        public async Task<EvOwner?> UpdateEvOwnerAsync(string nic, RegisterEvOwnerRequest updateRequest)
        {
            var existingEvOwner = await GetEvOwnerByNicAsync(nic);
            if (existingEvOwner == null)
            {
                return null;
            }

            // Check if email is being changed and if new email already exists
            if (updateRequest.Email != existingEvOwner.Email)
            {
                var emailExists = await _evOwnersCollection
                    .Find(e => e.Email == updateRequest.Email && e.NIC != nic)
                    .FirstOrDefaultAsync();

                if (emailExists != null)
                {
                    throw new InvalidOperationException("Email already exists for another EV Owner");
                }
            }

            var updateDefinition = Builders<EvOwner>.Update
                .Set(e => e.FullName, updateRequest.FullName)
                .Set(e => e.Email, updateRequest.Email)
                .Set(e => e.PhoneNumber, updateRequest.PhoneNumber)
                .Set(e => e.Address, updateRequest.Address)
                .Set(e => e.VehicleNumber, updateRequest.VehicleNumber)
                .Set(e => e.VehicleModel, updateRequest.VehicleModel)
                .Set(e => e.UpdatedAt, DateTime.UtcNow);

            await _evOwnersCollection.UpdateOneAsync(
                e => e.NIC == nic,
                updateDefinition
            );

            // Update password if provided
            if (!string.IsNullOrEmpty(updateRequest.Password))
            {
                var userUpdateDefinition = Builders<User>.Update
                    .Set(u => u.Password, _authService.HashPassword(updateRequest.Password));

                await _usersCollection.UpdateOneAsync(
                    u => u.Username == nic && u.Role == "EVOwner",
                    userUpdateDefinition
                );
            }

            return await GetEvOwnerByNicAsync(nic);
        }

        /// <summary>
        /// Deactivate EV Owner account (self-service)
        /// </summary>
        /// <param name="nic">National Identity Card number</param>
        /// <returns>True if successfully deactivated</returns>
        public async Task<bool> DeactivateEvOwnerAsync(string nic)
        {
            var evOwner = await GetEvOwnerByNicAsync(nic);
            if (evOwner == null || !evOwner.IsActive)
            {
                return false;
            }

            var updateDefinition = Builders<EvOwner>.Update
                .Set(e => e.IsActive, false)
                .Set(e => e.DeactivatedAt, DateTime.UtcNow)
                .Set(e => e.UpdatedAt, DateTime.UtcNow);

            var result = await _evOwnersCollection.UpdateOneAsync(
                e => e.NIC == nic && e.IsActive,
                updateDefinition
            );

            if (result.ModifiedCount > 0)
            {
                // Also deactivate the corresponding user entry
                var userUpdateDefinition = Builders<User>.Update
                    .Set(u => u.IsActive, false);

                await _usersCollection.UpdateOneAsync(
                    u => u.Username == nic && u.Role == "EVOwner",
                    userUpdateDefinition
                );

                // Send deactivation email
                try
                {
                    await _emailService.SendDeactivationEmailAsync(
                        evOwner.Email,
                        evOwner.FullName
                    );
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Warning: Failed to send deactivation email: {ex.Message}");
                }

                return true;
            }

            return false;
        }

        /// <summary>
        /// Reactivate EV Owner account (admin only)
        /// </summary>
        /// <param name="nic">National Identity Card number</param>
        /// <returns>True if successfully reactivated</returns>
        public async Task<bool> ReactivateEvOwnerAsync(string nic)
        {
            var updateDefinition = Builders<EvOwner>.Update
                .Set(e => e.IsActive, true)
                .Set(e => e.DeactivatedAt, (DateTime?)null)
                .Set(e => e.UpdatedAt, DateTime.UtcNow);

            var result = await _evOwnersCollection.UpdateOneAsync(
                e => e.NIC == nic && !e.IsActive,
                updateDefinition
            );

            if (result.ModifiedCount > 0)
            {
                // Also reactivate the corresponding user entry
                var userUpdateDefinition = Builders<User>.Update
                    .Set(u => u.IsActive, true);

                await _usersCollection.UpdateOneAsync(
                    u => u.Username == nic && u.Role == "EVOwner",
                    userUpdateDefinition
                );

                return true;
            }

            return false;
        }

        /// <summary>
        /// Get all EV Owners (admin function)
        /// </summary>
        /// <returns>List of all EV Owners</returns>
        public async Task<List<EvOwner>> GetAllEvOwnersAsync()
        {
            return await _evOwnersCollection
                .Find(_ => true)
                .SortByDescending(e => e.CreatedAt)
                .ToListAsync();
        }
    }
}