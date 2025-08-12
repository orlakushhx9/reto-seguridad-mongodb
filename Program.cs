using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using MongoDB.Driver;
using BCrypt.Net;
using System.Security.Claims;

internal class Program
{
    private static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Add services to the container.
        builder.Services.AddControllers();
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen();

        // MongoDB Configuration
        var mongoConnectionString = builder.Configuration["MongoDB:ConnectionString"] ?? "mongodb://localhost:27017";
        var databaseName = builder.Configuration["MongoDB:DatabaseName"] ?? "retodb";

        builder.Services.AddSingleton<IMongoClient>(provider =>
        {
            var settings = MongoClientSettings.FromConnectionString(mongoConnectionString);
            settings.ServerSelectionTimeout = TimeSpan.FromSeconds(5);
            return new MongoClient(settings);
        });

        builder.Services.AddSingleton<IMongoDatabase>(provider =>
        {
            var client = provider.GetRequiredService<IMongoClient>();
            return client.GetDatabase(databaseName);
        });

// JWT Config
var jwtSecretKey = builder.Configuration["Jwt:SecretKey"]!;
var jwtIssuer = builder.Configuration["Jwt:Issuer"]!;
var jwtAudience = builder.Configuration["Jwt:Audience"]!;

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecretKey))
        };
    });


        builder.Services.AddAuthorization();

        // CORS Configuration
        builder.Services.AddCors(options =>
        {
            options.AddPolicy("AllowAll", policy =>
            {
                policy.AllowAnyOrigin()
                      .AllowAnyMethod()
                      .AllowAnyHeader();
            });
        });

        var app = builder.Build();

        // Configure the HTTP request pipeline.
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        app.UseHttpsRedirection();
        app.UseCors("AllowAll");
        app.UseAuthentication();
        app.UseAuthorization();

        // API Endpoints
        app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestamp = DateTime.UtcNow }));

        // Public endpoints
        app.MapPost("/register", async (CreateUserDto userDto, IMongoDatabase database, ILogger<Program> logger) =>
        {
            try
            {
                var collection = database.GetCollection<User>("users");

                // Check if user exists
                var existingUser = await collection.Find(u => u.Username == userDto.Username && u.IsActive).FirstOrDefaultAsync();
                if (existingUser != null)
                {
                    return Results.Conflict(new { error = "Username already exists" });
                }

                var user = new User
                {
                    Username = userDto.Username,
                    Roles = userDto.Roles,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true
                };

                user.SetPassword(userDto.Password);

                await collection.InsertOneAsync(user);

                logger.LogInformation("User registered successfully: {Username}", userDto.Username);
                return Results.Created($"/users/{user.Id}", user.ToResponseDto());
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error registering user: {Username}", userDto.Username);
                return Results.Problem("Error creating user");
            }
        });

        app.MapPost("/login", async (LoginDto loginDto, IMongoDatabase database, IConfiguration configuration, ILogger<Program> logger) =>
        {
            try
            {
                var collection = database.GetCollection<User>("users");
                var user = await collection.Find(u => u.Username == loginDto.Username && u.IsActive).FirstOrDefaultAsync();

                if (user == null || !user.VerifyPassword(loginDto.Password))
                {
                    return Results.Unauthorized();
                }

                var jwtService = new JwtService(configuration);
                var token = jwtService.GenerateToken(user);

                logger.LogInformation("Successful login for user: {Username}", loginDto.Username);
                return Results.Ok(new { token, message = "Login successful" });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error during login for user: {Username}", loginDto.Username);
                return Results.Problem("Error during authentication");
            }
        });

        // Protected endpoints
        app.MapGet("/users", async (IMongoDatabase database, ClaimsPrincipal user, ILogger<Program> logger) =>
        {
            try
            {
                if (!user.Identity?.IsAuthenticated ?? true)
                {
                    return Results.Unauthorized();
                }

                var collection = database.GetCollection<User>("users");
                var users = await collection.Find(u => u.IsActive).ToListAsync();
                var userDtos = users.Select(u => u.ToResponseDto()).ToList();

                return Results.Ok(userDtos);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error getting users");
                return Results.Problem("Error retrieving users");
            }
        }).RequireAuthorization();

        app.MapGet("/users/{id}", async (string id, IMongoDatabase database, ClaimsPrincipal user, ILogger<Program> logger) =>
        {
            try
            {
                if (!user.Identity?.IsAuthenticated ?? true)
                {
                    return Results.Unauthorized();
                }

                if (!MongoDB.Bson.ObjectId.TryParse(id, out var objectId))
                {
                    return Results.NotFound();
                }

                var collection = database.GetCollection<User>("users");
                var userResult = await collection.Find(u => u.Id == objectId && u.IsActive).FirstOrDefaultAsync();

                if (userResult == null)
                {
                    return Results.NotFound();
                }

                return Results.Ok(userResult.ToResponseDto());
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error getting user: {Id}", id);
                return Results.Problem("Error retrieving user");
            }
        }).RequireAuthorization();

        app.MapPut("/users/{username}/password", async (string username, UpdatePasswordDto updateDto, IMongoDatabase database, ClaimsPrincipal user, ILogger<Program> logger) =>
        {
            try
            {
                if (!user.Identity?.IsAuthenticated ?? true)
                {
                    return Results.Unauthorized();
                }

                // Verify user can only change their own password
                var currentUsername = user.FindFirst(ClaimTypes.Name)?.Value;
                if (currentUsername != username)
                {
                    return Results.Forbid();
                }

                var collection = database.GetCollection<User>("users");
                var userToUpdate = await collection.Find(u => u.Username == username && u.IsActive).FirstOrDefaultAsync();

                if (userToUpdate == null || !userToUpdate.VerifyPassword(updateDto.CurrentPassword))
                {
                    return Results.BadRequest(new { error = "Invalid current password" });
                }

                userToUpdate.SetPassword(updateDto.NewPassword);

                var filter = Builders<User>.Filter.Eq(u => u.Id, userToUpdate.Id);
                var update = Builders<User>.Update.Set(u => u.PasswordHash, userToUpdate.PasswordHash);

                await collection.UpdateOneAsync(filter, update);

                logger.LogInformation("Password updated successfully for user: {Username}", username);
                return Results.Ok(new { message = "Password updated successfully" });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error updating password for user: {Username}", username);
                return Results.Problem("Error updating password");
            }
        }).RequireAuthorization();

        app.MapDelete("/users/{id}", async (string id, IMongoDatabase database, ClaimsPrincipal user, ILogger<Program> logger) =>
        {
            try
            {
                if (!user.Identity?.IsAuthenticated ?? true)
                {
                    return Results.Unauthorized();
                }

                // Verify only admins can delete users
                var roles = user.FindFirst(ClaimTypes.Role)?.Value;
                if (roles == null || !roles.Contains("admin"))
                {
                    return Results.Forbid();
                }

                if (!MongoDB.Bson.ObjectId.TryParse(id, out var objectId))
                {
                    return Results.NotFound();
                }

                var collection = database.GetCollection<User>("users");
                var filter = Builders<User>.Filter.Eq(u => u.Id, objectId);
                var update = Builders<User>.Update.Set(u => u.IsActive, false);

                var result = await collection.UpdateOneAsync(filter, update);

                if (result.ModifiedCount == 0)
                {
                    return Results.NotFound();
                }

                logger.LogInformation("User deleted successfully: {Id}", id);
                return Results.Ok(new { message = "User deleted successfully" });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error deleting user: {Id}", id);
                return Results.Problem("Error deleting user");
            }
        }).RequireAuthorization();

        app.Run();
    }
}

// Data Models
public class User
{
    public MongoDB.Bson.ObjectId Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = new List<string>();
    public DateTime CreatedAt { get; set; }
    public bool IsActive { get; set; } = true;

    public void SetPassword(string password)
    {
        PasswordHash = BCrypt.Net.BCrypt.HashPassword(password);
    }

    public bool VerifyPassword(string password)
    {
        return BCrypt.Net.BCrypt.Verify(password, PasswordHash);
    }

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

public class CreateUserDto
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = new List<string> { "user" };
}

public class LoginDto
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class UserResponseDto
{
    public string Id { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = new List<string>();
    public DateTime CreatedAt { get; set; }
}

public class UpdatePasswordDto
{
    public string CurrentPassword { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}

// JWT Service
public class JwtService
{
    private readonly string _secretKey;
    private readonly string _issuer;
    private readonly string _audience;

    public JwtService(IConfiguration configuration)
    {
        _secretKey = configuration["Jwt:SecretKey"] ?? "cd015665-070c-44df-ac59-61595b0568a8";
        _issuer = configuration["Jwt:Issuer"] ?? "RetoSeguridadAPI";
        _audience = configuration["Jwt:Audience"] ?? "RetoSeguridadAPI";
    }

    public string GenerateToken(User user)
    {
        var tokenHandler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
        var key = Encoding.UTF8.GetBytes(_secretKey);
        
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Role, string.Join(",", user.Roles))
        };

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddHours(24),
            Issuer = _issuer,
            Audience = _audience,
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }
}