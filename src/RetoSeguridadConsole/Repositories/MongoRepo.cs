using MongoDB.Driver;
using RetoSeguridadConsole.Models;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;

namespace RetoSeguridadConsole.Repositories
{
    public interface IUserRepository
    {
        Task<List<UserResponseDto>> GetAllUsersAsync();
        Task<UserResponseDto?> GetUserByIdAsync(string id);
        Task<UserResponseDto?> GetUserByUsernameAsync(string username);
        Task<User?> GetUserForAuthAsync(string username);
        Task<UserResponseDto> CreateUserAsync(CreateUserDto userDto);
        Task<bool> UpdatePasswordAsync(string username, string currentPassword, string newPassword);
        Task<bool> DeleteUserAsync(string id);
        Task<bool> UserExistsAsync(string username);
    }

    public class UserRepository : IUserRepository
    {
        private readonly IMongoCollection<User> _users;
        private readonly ILogger<UserRepository> _logger;

        public UserRepository(IMongoDatabase database, ILogger<UserRepository> logger)
        {
            _users = database.GetCollection<User>("users");
            _logger = logger;
        }

        public async Task<List<UserResponseDto>> GetAllUsersAsync()
        {
            try
            {
                var users = await _users.Find(u => u.IsActive).ToListAsync();
                return users.Select(u => u.ToResponseDto()).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all users");
                throw new InvalidOperationException("Error retrieving users", ex);
            }
        }

        public async Task<UserResponseDto?> GetUserByIdAsync(string id)
        {
            try
            {
                if (!ObjectId.TryParse(id, out var objectId))
                    return null;

                var user = await _users.Find(u => u.Id == objectId && u.IsActive).FirstOrDefaultAsync();
                return user?.ToResponseDto();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user by id: {Id}", id);
                throw new InvalidOperationException("Error retrieving user", ex);
            }
        }

        public async Task<UserResponseDto?> GetUserByUsernameAsync(string username)
        {
            try
            {
                var user = await _users.Find(u => u.Username == username && u.IsActive).FirstOrDefaultAsync();
                return user?.ToResponseDto();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user by username: {Username}", username);
                throw new InvalidOperationException("Error retrieving user", ex);
            }
        }

        public async Task<User?> GetUserForAuthAsync(string username)
        {
            try
            {
                var user = await _users.Find(u => u.Username == username && u.IsActive)
                    .FirstOrDefaultAsync();
                
                return user;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user for auth: {Username}", username);
                throw new InvalidOperationException("Error retrieving user for authentication", ex);
            }
        }

        public async Task<UserResponseDto> CreateUserAsync(CreateUserDto userDto)
        {
            try
            {
                // Verificar si el usuario ya existe
                if (await UserExistsAsync(userDto.Username))
                {
                    throw new InvalidOperationException("Username already exists");
                }

                var user = new User
                {
                    Username = userDto.Username,
                    Roles = userDto.Roles,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true
                };

                user.SetPassword(userDto.Password);

                await _users.InsertOneAsync(user);
                
                return user.ToResponseDto();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating user: {Username}", userDto.Username);
                throw;
            }
        }

        public async Task<bool> UpdatePasswordAsync(string username, string currentPassword, string newPassword)
        {
            try
            {
                var user = await GetUserForAuthAsync(username);
                if (user == null)
                    return false;

                // Verificar contraseña actual
                if (!user.VerifyPassword(currentPassword))
                    return false;

                // Actualizar contraseña
                user.SetPassword(newPassword);
                
                var filter = Builders<User>.Filter.Eq(u => u.Id, user.Id);
                var update = Builders<User>.Update.Set(u => u.PasswordHash, user.PasswordHash);
                
                var result = await _users.UpdateOneAsync(filter, update);
                return result.ModifiedCount > 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating password for user: {Username}", username);
                throw new InvalidOperationException("Error updating password", ex);
            }
        }

        public async Task<bool> DeleteUserAsync(string id)
        {
            try
            {
                if (!ObjectId.TryParse(id, out var objectId))
                    return false;

                var filter = Builders<User>.Filter.Eq(u => u.Id, objectId);
                var update = Builders<User>.Update.Set(u => u.IsActive, false);
                
                var result = await _users.UpdateOneAsync(filter, update);
                return result.ModifiedCount > 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting user: {Id}", id);
                throw new InvalidOperationException("Error deleting user", ex);
            }
        }

        public async Task<bool> UserExistsAsync(string username)
        {
            try
            {
                var count = await _users.CountDocumentsAsync(u => u.Username == username && u.IsActive);
                return count > 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking if user exists: {Username}", username);
                throw new InvalidOperationException("Error checking user existence", ex);
            }
        }
    }
}
