using System.Collections.Generic;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using BCrypt.Net;

namespace RetoSeguridadConsole.Models
{
    public class User
    {
        [BsonId]
        public ObjectId Id { get; set; }
        
        [BsonElement("username")]
        public string Username { get; set; } = string.Empty;
        
        // Contraseña hasheada con BCrypt
        [BsonElement("passwordHash")]
        public string PasswordHash { get; set; } = string.Empty;
        
        [BsonElement("roles")]
        public List<string> Roles { get; set; } = new List<string>();
        
        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        [BsonElement("lastLogin")]
        public DateTime? LastLogin { get; set; }
        
        [BsonElement("isActive")]
        public bool IsActive { get; set; } = true;

        // Método para hashear contraseña
        public void SetPassword(string password)
        {
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password, BCrypt.Net.BCrypt.GenerateSalt(12));
        }

        // Método para verificar contraseña
        public bool VerifyPassword(string password)
        {
            return BCrypt.Net.BCrypt.Verify(password, PasswordHash);
        }

        // Método para convertir a DTO de respuesta
        public UserResponseDto ToResponseDto()
        {
            return new UserResponseDto
            {
                Id = Id.ToString(),
                Username = Username,
                Roles = Roles,
                CreatedAt = CreatedAt
            };
        }
    }
}
