// Services/StationOperatorInvitationService.cs
// Service for managing Station Operator invitations and registrations
// Handles invitation creation, validation, usage tracking, and cancellation
// Creates Station Operator and User records upon successful registration
// Uses MongoDB for data storage with appropriate indexing

using System;
using System.Collections.Generic;
using EVCharging.Models;
using MongoDB.Driver;
using System.Security.Cryptography;

namespace EVCharging.Services
{
    public class StationOperatorInvitationService
    {
        private readonly IMongoDatabase _database;
        private readonly IMongoCollection<OperatorInvitation> _invitationsCollection;
        private readonly IMongoCollection<StationOperator> _operatorsCollection;
        private readonly IMongoCollection<User> _usersCollection;

        public StationOperatorInvitationService(IMongoDatabase database)
        {
            _database = database;
            _invitationsCollection = _database.GetCollection<OperatorInvitation>("OperatorInvitations");
            _operatorsCollection = _database.GetCollection<StationOperator>("StationOperators");
            _usersCollection = _database.GetCollection<User>("Users");

            // Create indexes
            CreateIndexes();
        }

        /// <summary>
        /// Create database indexes for optimal query performance
        /// </summary>
        private void CreateIndexes()
        {
            var emailIndexModel = new CreateIndexModel<OperatorInvitation>(
                Builders<OperatorInvitation>.IndexKeys.Ascending(i => i.Email));
            
            var tokenIndexModel = new CreateIndexModel<OperatorInvitation>(
                Builders<OperatorInvitation>.IndexKeys.Ascending(i => i.Token));

            _invitationsCollection.Indexes.CreateMany(new[] { emailIndexModel, tokenIndexModel });
        }

        /// <summary>
        /// Create new invitation token for email
        /// </summary>
        /// <param name="email">Email address</param>
        /// <returns>Created invitation</returns>
        public async Task<OperatorInvitation> CreateInvitationAsync(string email)
        {
            // Invalidate any existing pending invitations for this email
            await InvalidateExistingInvitationsAsync(email);

            var invitation = new OperatorInvitation
            {
                Email = email,
                Token = GenerateSecureToken(),
                IsUsed = false,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddDays(7) // Token valid for 7 days
            };

            await _invitationsCollection.InsertOneAsync(invitation);
            return invitation;
        }

        /// <summary>
        /// Get invitation by token
        /// </summary>
        /// <param name="token">Invitation token</param>
        /// <returns>Invitation details</returns>
        public async Task<OperatorInvitation?> GetInvitationByTokenAsync(string token)
        {
            return await _invitationsCollection
                .Find(i => i.Token == token)
                .FirstOrDefaultAsync();
        }

        /// <summary>
        /// Get pending invitation by email
        /// </summary>
        /// <param name="email">Email address</param>
        /// <returns>Pending invitation</returns>
        public async Task<OperatorInvitation?> GetPendingInvitationByEmailAsync(string email)
        {
            return await _invitationsCollection
                .Find(i => i.Email == email && !i.IsUsed && i.ExpiresAt > DateTime.UtcNow)
                .SortByDescending(i => i.CreatedAt)
                .FirstOrDefaultAsync();
        }

        /// <summary>
        /// Get all pending invitations
        /// </summary>
        /// <returns>List of pending invitations</returns>
        public async Task<List<OperatorInvitation>> GetAllPendingInvitationsAsync()
        {
            return await _invitationsCollection
                .Find(i => !i.IsUsed)
                .SortByDescending(i => i.CreatedAt)
                .ToListAsync();
        }

        /// <summary>
        /// Mark invitation as used
        /// </summary>
        /// <param name="invitationId">Invitation ID</param>
        /// <returns>Update success</returns>
        public async Task<bool> MarkInvitationAsUsedAsync(string invitationId)
        {
            var updateDefinition = Builders<OperatorInvitation>.Update
                .Set(i => i.IsUsed, true)
                .Set(i => i.UsedAt, DateTime.UtcNow);

            var result = await _invitationsCollection.UpdateOneAsync(
                i => i.Id == invitationId,
                updateDefinition
            );

            return result.ModifiedCount > 0;
        }

        /// <summary>
        /// Cancel invitation
        /// </summary>
        /// <param name="invitationId">Invitation ID</param>
        /// <returns>Deletion success</returns>
        public async Task<bool> CancelInvitationAsync(string invitationId)
        {
            var result = await _invitationsCollection.DeleteOneAsync(i => i.Id == invitationId);
            return result.DeletedCount > 0;
        }

        /// <summary>
        /// Create Station Operator record
        /// </summary>
        /// <param name="stationOperator">Station operator details</param>
        /// <returns>Created operator</returns>
        public async Task<StationOperator> CreateStationOperatorAsync(StationOperator stationOperator)
        {
            await _operatorsCollection.InsertOneAsync(stationOperator);
            return stationOperator;
        }

        /// <summary>
        /// Create User account
        /// </summary>
        /// <param name="user">User details</param>
        /// <returns>Created user</returns>
        public async Task<User> CreateUserAccountAsync(User user)
        {
            await _usersCollection.InsertOneAsync(user);
            return user;
        }

        /// <summary>
        /// Get operator by email
        /// </summary>
        /// <param name="email">Email address</param>
        /// <returns>Station operator</returns>
        public async Task<StationOperator?> GetOperatorByEmailAsync(string email)
        {
            return await _operatorsCollection
                .Find(o => o.Email == email)
                .FirstOrDefaultAsync();
        }

        /// <summary>
        /// Get operator by operator ID
        /// </summary>
        /// <param name="operatorId">Operator ID</param>
        /// <returns>Station operator</returns>
        public async Task<StationOperator?> GetOperatorByOperatorIdAsync(string operatorId)
        {
            return await _operatorsCollection
                .Find(o => o.OperatorId == operatorId)
                .FirstOrDefaultAsync();
        }

        /// <summary>
        /// Invalidate existing pending invitations for email
        /// </summary>
        /// <param name="email">Email address</param>
        private async Task InvalidateExistingInvitationsAsync(string email)
        {
            var updateDefinition = Builders<OperatorInvitation>.Update
                .Set(i => i.IsUsed, true)
                .Set(i => i.UsedAt, DateTime.UtcNow);

            await _invitationsCollection.UpdateManyAsync(
                i => i.Email == email && !i.IsUsed,
                updateDefinition
            );
        }

        /// <summary>
        /// Generate cryptographically secure random token
        /// </summary>
        /// <returns>Secure token string</returns>
        private string GenerateSecureToken()
        {
            var randomBytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(randomBytes);
            }
            return Convert.ToBase64String(randomBytes)
                .Replace("+", "-")
                .Replace("/", "_")
                .Replace("=", "");
        }
    }
}