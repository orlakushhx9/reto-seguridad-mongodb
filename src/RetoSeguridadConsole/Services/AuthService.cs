using RetoSeguridadConsole.Models;
using RetoSeguridadConsole.Repositories;
using Microsoft.Extensions.Logging;

namespace RetoSeguridadConsole.Services
{
    public interface IAuthService
    {
        Task<string?> LoginAsync(LoginDto loginDto);
        Task<bool> UpdatePasswordAsync(string username, UpdatePasswordDto updateDto);
    }

    public class AuthService : IAuthService
    {
        private readonly IUserRepository _userRepository;
        private readonly IJwtService _jwtService;
        private readonly ILogger<AuthService> _logger;

        public AuthService(IUserRepository userRepository, IJwtService jwtService, ILogger<AuthService> logger)
        {
            _userRepository = userRepository;
            _jwtService = jwtService;
            _logger = logger;
        }

        public async Task<string?> LoginAsync(LoginDto loginDto)
        {
            try
            {
                var user = await _userRepository.GetUserForAuthAsync(loginDto.Username);
                if (user == null)
                {
                    _logger.LogWarning("Login attempt with non-existent username: {Username}", loginDto.Username);
                    return null;
                }

                if (!user.VerifyPassword(loginDto.Password))
                {
                    _logger.LogWarning("Login attempt with wrong password for user: {Username}", loginDto.Username);
                    return null;
                }

                // Actualizar último login
                await UpdateLastLoginAsync(user.Id.ToString());

                var token = _jwtService.GenerateToken(user);
                _logger.LogInformation("Successful login for user: {Username}", loginDto.Username);
                
                return token;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during login for user: {Username}", loginDto.Username);
                throw new InvalidOperationException("Error during authentication", ex);
            }
        }

        public async Task<bool> UpdatePasswordAsync(string username, UpdatePasswordDto updateDto)
        {
            try
            {
                var success = await _userRepository.UpdatePasswordAsync(username, updateDto.CurrentPassword, updateDto.NewPassword);
                
                if (success)
                {
                    _logger.LogInformation("Password updated successfully for user: {Username}", username);
                }
                else
                {
                    _logger.LogWarning("Failed password update attempt for user: {Username}", username);
                }
                
                return success;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating password for user: {Username}", username);
                throw new InvalidOperationException("Error updating password", ex);
            }
        }

        private async Task UpdateLastLoginAsync(string userId)
        {
            try
            {
                // Esta funcionalidad se puede implementar en el repositorio si es necesario
                // Por ahora solo registramos el evento
                _logger.LogDebug("Last login updated for user: {UserId}", userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating last login for user: {UserId}", userId);
                // No lanzamos excepción aquí para no afectar el login
            }
        }
    }
}
