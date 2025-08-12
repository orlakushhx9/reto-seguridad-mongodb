# Reto de Seguridad - Aplicación Consola con MongoDB y API

## Resumen del Proyecto

Este proyecto implementa una aplicación consola segura para gestionar usuarios con MongoDB y una API REST protegida. El código original contenía múltiples vulnerabilidades de seguridad que han sido identificadas y corregidas aplicando principios de codificación segura.

## Vulnerabilidades Detectadas y Correcciones

### 1. **Secretos Hardcodeados** ❌ → ✅

**Problema Original:**
```csharp
// Conexión hardcodeada en Program.cs
static string mongoConn = "mongodb://admin:admin123@localhost:27017";
```

**Corrección Implementada:**
- Uso de variables de entorno y User Secrets
- Configuración centralizada en `appsettings.json`
- Inyección de dependencias para configuración

```csharp
var mongoConnectionString = context.Configuration["MongoDB:ConnectionString"] 
    ?? throw new InvalidOperationException("MongoDB connection string not configured");
```

### 2. **Contraseñas en Texto Plano** ❌ → ✅

**Problema Original:**
```csharp
public string Password { get; set; } // Almacenado en texto plano
```

**Corrección Implementada:**
- Hashing con BCrypt (salt 12)
- Métodos seguros para establecer y verificar contraseñas
- Campo `PasswordHash` en lugar de `Password`

```csharp
public void SetPassword(string password)
{
    PasswordHash = BCrypt.Net.BCrypt.HashPassword(password, BCrypt.Net.BCrypt.GenerateSalt(12));
}

public bool VerifyPassword(string password)
{
    return BCrypt.Net.BCrypt.Verify(password, PasswordHash);
}
```

### 3. **Token Estático** ❌ → ✅

**Problema Original:**
```csharp
return Results.Ok("token-123"); // Token fijo
```

**Corrección Implementada:**
- Implementación completa de JWT
- Tokens dinámicos con claims de usuario
- Validación de tokens con middleware personalizado

```csharp
public string GenerateToken(User user)
{
    var claims = new List<Claim>
    {
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(ClaimTypes.Name, user.Username),
        new Claim(ClaimTypes.Role, string.Join(",", user.Roles))
    };
    // ... generación de token JWT
}
```

### 4. **Exposición de Datos Sensibles** ❌ → ✅

**Problema Original:**
```csharp
// Endpoints devolvían objetos User completos con Password
return users; // Incluía Password en texto plano
```

**Corrección Implementada:**
- DTOs para separar datos de entrada/salida
- `UserResponseDto` sin información sensible
- Proyecciones en MongoDB para excluir datos sensibles

```csharp
public UserResponseDto ToResponseDto()
{
    return new UserResponseDto
    {
        Id = Id.ToString(),
        Username = Username,
        Roles = Roles,
        CreatedAt = CreatedAt
        // Sin PasswordHash
    };
}
```

### 5. **Llamadas Bloqueantes** ❌ → ✅

**Problema Original:**
```csharp
public List<User> GetAllUsers()
{
    return _db.GetCollection<User>("users").Find(FilterDefinition<User>.Empty).ToList();
}
```

**Corrección Implementada:**
- Métodos asíncronos en todo el repositorio
- Uso de `FindAsync`, `InsertOneAsync`, etc.
- No bloqueo del hilo principal

```csharp
public async Task<List<UserResponseDto>> GetAllUsersAsync()
{
    var users = await _users.Find(u => u.IsActive)
        .Project(u => u.ToResponseDto())
        .ToListAsync();
    return users;
}
```

### 6. **Creación Repetida de MongoClient** ❌ → ✅

**Problema Original:**
```csharp
public MongoRepo(string conn)
{
    var client = new MongoClient(conn); // Creado cada vez
    _db = client.GetDatabase("retodb");
}
```

**Corrección Implementada:**
- Inyección de dependencias con `AddSingleton`
- Un solo `MongoClient` por aplicación
- Configuración centralizada

```csharp
services.AddSingleton<IMongoClient>(provider =>
{
    var settings = MongoClientSettings.FromConnectionString(mongoConnectionString);
    return new MongoClient(settings);
});
```

### 7. **Bug en UpdatePassword** ❌ → ✅

**Problema Original:**
```csharp
// Filtro mal formado: compara contraseña con username
var filter = Builders<User>.Filter.Eq(x => x.Password, username);
```

**Corrección Implementada:**
- Filtro correcto por ID de usuario
- Verificación de contraseña actual antes de actualizar
- Actualización segura del hash

```csharp
public async Task<bool> UpdatePasswordAsync(string username, string currentPassword, string newPassword)
{
    var user = await GetUserForAuthAsync(username);
    if (!user.VerifyPassword(currentPassword)) return false;
    
    user.SetPassword(newPassword);
    var filter = Builders<User>.Filter.Eq(u => u.Id, user.Id);
    var update = Builders<User>.Update.Set(u => u.PasswordHash, user.PasswordHash);
    return (await _users.UpdateOneAsync(filter, update)).ModifiedCount > 0;
}
```

### 8. **Falta de Validación** ❌ → ✅

**Problema Original:**
```csharp
// Sin validación de inputs
public void AddUser(User u)
{
    _db.GetCollection<User>("users").InsertOne(u);
}
```

**Corrección Implementada:**
- Validación con Data Annotations
- FluentValidation para validaciones complejas
- Validación en DTOs y modelos

```csharp
public class CreateUserDtoValidator : AbstractValidator<CreateUserDto>
{
    public CreateUserDtoValidator()
    {
        RuleFor(x => x.Username)
            .NotEmpty()
            .Length(3, 50)
            .Matches("^[a-zA-Z0-9_]+$");
        
        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(6)
            .Matches("[A-Z]")
            .Matches("[a-z]")
            .Matches("[0-9]");
    }
}
```

### 9. **Manejo Pobre de Errores** ❌ → ✅

**Problema Original:**
```csharp
// Sin manejo de excepciones
_db.GetCollection<User>("users").InsertOne(u);
```

**Corrección Implementada:**
- Try-catch en todas las operaciones
- Logging estructurado
- Respuestas de error apropiadas
- Middleware de manejo de errores

```csharp
try
{
    var user = await userRepository.CreateUserAsync(userDto);
    return Results.Created($"/users/{user.Id}", user);
}
catch (InvalidOperationException ex) when (ex.Message.Contains("already exists"))
{
    return Results.Conflict(new { error = "Username already exists" });
}
catch (Exception ex)
{
    logger.LogError(ex, "Error creating user: {Username}", userDto.Username);
    return Results.Problem("Error creating user");
}
```

### 10. **Configuración de Seguridad Básica** ❌ → ✅

**Problema Original:**
```csharp
// Sin CORS, sin HTTPS, sin autenticación
app.Run("http://localhost:5000");
```

**Corrección Implementada:**
- CORS configurado de forma segura
- Middleware de autenticación JWT
- Headers de seguridad
- Rate limiting (preparado)

```csharp
services.AddCors(options =>
{
    options.AddPolicy("SecureCors", policy =>
    {
        policy.WithOrigins("http://localhost:3000")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});
```

## Estructura del Proyecto

```
src/RetoSeguridadConsole/
├── Models/
│   ├── User.cs              # Modelo con hashing de contraseñas
│   └── UserDto.cs           # DTOs para entrada/salida
├── Services/
│   ├── JwtService.cs        # Servicio JWT
│   └── AuthService.cs       # Servicio de autenticación
├── Repositories/
│   └── MongoRepo.cs         # Repositorio asíncrono con DI
├── Middleware/
│   └── JwtMiddleware.cs     # Middleware de autenticación
├── ApiStarter.cs            # API segura con validación
├── Program.cs               # Configuración con DI
└── appsettings.json         # Configuración segura

tests/RetoSeguridadConsole.Tests/
└── UserTests.cs             # Tests unitarios completos
```

## Configuración

### Variables de Entorno Requeridas

```bash
# MongoDB
MongoDB__ConnectionString=mongodb://admin:admin123@localhost:27017
MongoDB__DatabaseName=retodb

# JWT
Jwt__SecretKey=your-super-secret-key-with-at-least-32-characters
Jwt__Issuer=RetoSeguridadConsole
Jwt__Audience=RetoSeguridadConsole
```

### User Secrets (Desarrollo)

```bash
dotnet user-secrets set "MongoDB:ConnectionString" "mongodb://admin:admin123@localhost:27017"
dotnet user-secrets set "Jwt:SecretKey" "your-super-secret-key-with-at-least-32-characters"
```

## Instalación y Ejecución

### 1. Levantar MongoDB

```bash
docker-compose up -d
```

### 2. Restaurar dependencias

```bash
dotnet restore
```

### 3. Ejecutar tests

```bash
dotnet test
```

### 4. Ejecutar aplicación

```bash
cd src/RetoSeguridadConsole
dotnet run
```

## Endpoints de la API

### Públicos
- `POST /register` - Registrar nuevo usuario
- `POST /login` - Autenticación
- `GET /health` - Estado de la aplicación

### Protegidos (requieren JWT)
- `GET /users` - Listar usuarios
- `GET /users/{id}` - Obtener usuario específico
- `PUT /users/{username}/password` - Cambiar contraseña
- `DELETE /users/{id}` - Eliminar usuario (solo admin)

## Tests Implementados

- ✅ Hashing de contraseñas con BCrypt
- ✅ Verificación de contraseñas
- ✅ Validación de DTOs
- ✅ Generación y validación de JWT
- ✅ Separación de datos sensibles
- ✅ Manejo de errores

## Mejoras de Seguridad Adicionales

1. **Rate Limiting**: Preparado para implementar limitación de intentos de login
2. **Auditoría**: Logging de todas las operaciones sensibles
3. **Soft Delete**: Usuarios marcados como inactivos en lugar de eliminados
4. **Validación de Entrada**: Sanitización y validación en todos los endpoints
5. **Headers de Seguridad**: Preparado para HTTPS y headers de seguridad

## Conclusión

Este proyecto demuestra la aplicación de principios de seguridad fundamentales:

- **Confidencialidad**: Contraseñas hasheadas, datos sensibles protegidos
- **Integridad**: Validación de entrada, manejo de errores
- **Disponibilidad**: Operaciones asíncronas, manejo de excepciones
- **Autenticación**: JWT tokens seguros
- **Autorización**: Control de acceso basado en roles

Todas las vulnerabilidades originales han sido corregidas siguiendo las mejores prácticas de seguridad en desarrollo de software.
