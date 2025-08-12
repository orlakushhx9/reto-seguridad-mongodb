using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using MongoDB.Driver;
using BCrypt.Net;
using System.Security.Claims;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Swagger + JWT Auth config
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Reto Seguridad API",
        Version = "v1",
        Description = "API REST segura para gestión de usuarios con JWT y MongoDB"
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header usando el esquema Bearer. Ejemplo: \"Authorization: Bearer {token}\"",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            new string[] {}
        }
    });
});

// MongoDB config
var mongoConnectionString = builder.Configuration["MongoDB:ConnectionString"]!;
var databaseName = builder.Configuration["MongoDB:DatabaseName"]!;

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

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AllowAll");

// Autenticación y autorización en el orden correcto
app.UseAuthentication();
app.UseAuthorization();

// Endpoints
app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestamp = DateTime.UtcNow }));

// Public: Registro
app.MapPost("/register", async (CreateUserDto userDto, IMongoDatabase database, ILogger<Program> logger) =>
{
    logger.LogInformation("Register request - Username: {Username}, Roles: {Roles}", 
        userDto.Username, string.Join(", ", userDto.Roles));
    
    var collection = database.GetCollection<User>("users");

    var existingUser = await collection.Find(u => u.Username == userDto.Username && u.IsActive).FirstOrDefaultAsync();
    if (existingUser != null)
    {
        logger.LogWarning("Register failed - Username already exists: {Username}", userDto.Username);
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
    
    logger.LogInformation("User registered successfully: {Username}, ID: {Id}", userDto.Username, user.Id);
    
    return Results.Created($"/users/{user.Id}", user.ToResponseDto());
});

// Public: Login con generación de token
app.MapPost("/login", async (LoginDto loginDto, IMongoDatabase database, IConfiguration config, ILogger<Program> logger) =>
{
    logger.LogInformation("Login attempt - Username: {Username}", loginDto.Username);
    
    var collection = database.GetCollection<User>("users");
    var user = await collection.Find(u => u.Username == loginDto.Username && u.IsActive).FirstOrDefaultAsync();

    if (user == null)
    {
        logger.LogWarning("Login failed - User not found: {Username}", loginDto.Username);
        return Results.Unauthorized();
    }

    var passwordValid = user.VerifyPassword(loginDto.Password);
    
    if (!passwordValid)
    {
        logger.LogWarning("Login failed - Invalid password for user: {Username}", loginDto.Username);
        return Results.Unauthorized();
    }

    var jwtService = new JwtService(config);
    var token = jwtService.GenerateToken(user);

    logger.LogInformation("Login successful for: {Username}", loginDto.Username);
    
    return Results.Ok(new { token });
});

// Protected: Obtener todos los usuarios
app.MapGet("/users", async (IMongoDatabase database, ClaimsPrincipal principal, ILogger<Program> logger) =>
{
    logger.LogInformation("Get users request - User: {Username}, Roles: {Roles}", 
        principal.Identity?.Name, 
        principal.FindFirst(ClaimTypes.Role)?.Value);
    
    var collection = database.GetCollection<User>("users");
    var users = await collection.Find(u => u.IsActive).ToListAsync();
    
    var response = users.Select(u => u.ToResponseDto()).ToList();
    
    return Results.Ok(response);
}).RequireAuthorization();

// Protected: Obtener usuario por id
app.MapGet("/users/{id}", async (string id, IMongoDatabase database) =>
{
    if (!MongoDB.Bson.ObjectId.TryParse(id, out var objectId))
        return Results.NotFound();

    var collection = database.GetCollection<User>("users");
    var userResult = await collection.Find(u => u.Id == objectId && u.IsActive).FirstOrDefaultAsync();
    return userResult != null ? Results.Ok(userResult.ToResponseDto()) : Results.NotFound();
}).RequireAuthorization();

// Protected: Actualizar contraseña
app.MapPut("/users/{username}/password", async (string username, UpdatePasswordDto updateDto, IMongoDatabase database, ClaimsPrincipal principal) =>
{
    var currentUsername = principal.FindFirst(ClaimTypes.Name)?.Value;
    if (currentUsername != username)
        return Results.Forbid();

    var collection = database.GetCollection<User>("users");
    var userToUpdate = await collection.Find(u => u.Username == username && u.IsActive).FirstOrDefaultAsync();
    if (userToUpdate == null || !userToUpdate.VerifyPassword(updateDto.CurrentPassword))
        return Results.BadRequest(new { error = "Invalid current password" });

    userToUpdate.SetPassword(updateDto.NewPassword);
    await collection.UpdateOneAsync(
        Builders<User>.Filter.Eq(u => u.Id, userToUpdate.Id),
        Builders<User>.Update.Set(u => u.PasswordHash, userToUpdate.PasswordHash)
    );

    return Results.Ok(new { message = "Password updated" });
}).RequireAuthorization();

// Protected: Eliminar usuario (solo admin)
app.MapDelete("/users/{id}", async (string id, IMongoDatabase database, ClaimsPrincipal principal) =>
{
    var roles = principal.FindFirst(ClaimTypes.Role)?.Value;
    if (roles == null || !roles.Contains("admin"))
        return Results.Forbid();

    if (!MongoDB.Bson.ObjectId.TryParse(id, out var objectId))
        return Results.NotFound();

    var collection = database.GetCollection<User>("users");
    var result = await collection.UpdateOneAsync(
        Builders<User>.Filter.Eq(u => u.Id, objectId),
        Builders<User>.Update.Set(u => u.IsActive, false)
    );

    return result.ModifiedCount > 0 ? Results.Ok(new { message = "User deleted" }) : Results.NotFound();
}).RequireAuthorization();

app.Run();

// Modelos y servicio JWT igual que antes pero usando ExpirationHours del appsettings
public class JwtService
{
    private readonly string _secretKey;
    private readonly string _issuer;
    private readonly string _audience;
    private readonly int _expirationHours;

    public JwtService(IConfiguration config)
    {
        _secretKey = config["Jwt:SecretKey"]!;
        _issuer = config["Jwt:Issuer"]!;
        _audience = config["Jwt:Audience"]!;
        _expirationHours = int.Parse(config["Jwt:ExpirationHours"] ?? "24");
    }

    public string GenerateToken(User user)
    {
        var tokenHandler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
        var key = Encoding.UTF8.GetBytes(_secretKey);

        var claims = new[]
        {
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Role, string.Join(",", user.Roles))
        };

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddHours(_expirationHours),
            Issuer = _issuer,
            Audience = _audience,
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256)
        };
        
        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }
}

public class User
{
    public MongoDB.Bson.ObjectId Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = new() { "user" };
    public DateTime CreatedAt { get; set; }
    public bool IsActive { get; set; } = true;

    public void SetPassword(string password) =>
        PasswordHash = BCrypt.Net.BCrypt.HashPassword(password);

    public bool VerifyPassword(string password) =>
        BCrypt.Net.BCrypt.Verify(password, PasswordHash);

    public UserResponseDto ToResponseDto() => new()
    {
        Id = Id.ToString(),
        Username = Username,
        Roles = Roles,
        CreatedAt = CreatedAt
    };
}

public record CreateUserDto(string Username, string Password, List<string> Roles);
public record LoginDto(string Username, string Password);
public record UserResponseDto
{
    public string Id { get; set; } = "";
    public string Username { get; set; } = "";
    public List<string> Roles { get; set; } = new();
    public DateTime CreatedAt { get; set; }
}
public record UpdatePasswordDto(string CurrentPassword, string NewPassword);
