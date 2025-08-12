# Ejemplos de Uso de la API

## Configuración Inicial

### 1. Variables de Entorno
```bash
# MongoDB
MongoDB__ConnectionString=mongodb://admin:admin123@localhost:27017
MongoDB__DatabaseName=retodb

# JWT
Jwt__SecretKey=your-super-secret-key-with-at-least-32-characters
Jwt__Issuer=RetoSeguridadConsole
Jwt__Audience=RetoSeguridadConsole
```

### 2. User Secrets (Desarrollo)
```bash
dotnet user-secrets set "MongoDB:ConnectionString" "mongodb://admin:admin123@localhost:27017"
dotnet user-secrets set "Jwt:SecretKey" "your-super-secret-key-with-at-least-32-characters"
```

## Endpoints de la API

### Base URL
```
http://localhost:5000
```

### 1. Registrar Usuario (Público)

**POST** `/register`

```bash
curl -X POST http://localhost:5000/register \
  -H "Content-Type: application/json" \
  -d '{
    "username": "nuevo_usuario",
    "password": "Password123",
    "roles": ["user"]
  }'
```

**Respuesta exitosa (201):**
```json
{
  "id": "507f1f77bcf86cd799439011",
  "username": "nuevo_usuario",
  "roles": ["user"],
  "createdAt": "2024-01-15T10:30:00.000Z"
}
```

**Respuesta de error (409 - Usuario ya existe):**
```json
{
  "error": "Username already exists"
}
```

### 2. Login (Público)

**POST** `/login`

```bash
curl -X POST http://localhost:5000/login \
  -H "Content-Type: application/json" \
  -d '{
    "username": "demo",
    "password": "demo123"
  }'
```

**Respuesta exitosa (200):**
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "message": "Login successful"
}
```

**Respuesta de error (401 - Credenciales inválidas):**
```json
{
  "error": "Unauthorized"
}
```

### 3. Listar Usuarios (Protegido)

**GET** `/users`

```bash
curl -X GET http://localhost:5000/users \
  -H "Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
```

**Respuesta exitosa (200):**
```json
[
  {
    "id": "507f1f77bcf86cd799439011",
    "username": "demo",
    "roles": ["admin"],
    "createdAt": "2024-01-15T10:30:00.000Z"
  },
  {
    "id": "507f1f77bcf86cd799439012",
    "username": "nuevo_usuario",
    "roles": ["user"],
    "createdAt": "2024-01-15T11:00:00.000Z"
  }
]
```

### 4. Obtener Usuario Específico (Protegido)

**GET** `/users/{id}`

```bash
curl -X GET http://localhost:5000/users/507f1f77bcf86cd799439011 \
  -H "Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
```

**Respuesta exitosa (200):**
```json
{
  "id": "507f1f77bcf86cd799439011",
  "username": "demo",
  "roles": ["admin"],
  "createdAt": "2024-01-15T10:30:00.000Z"
}
```

### 5. Cambiar Contraseña (Protegido)

**PUT** `/users/{username}/password`

```bash
curl -X PUT http://localhost:5000/users/demo/password \
  -H "Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..." \
  -H "Content-Type: application/json" \
  -d '{
    "currentPassword": "demo123",
    "newPassword": "NewPassword123"
  }'
```

**Respuesta exitosa (200):**
```json
{
  "message": "Password updated successfully"
}
```

**Respuesta de error (400 - Contraseña actual incorrecta):**
```json
{
  "error": "Invalid current password"
}
```

### 6. Eliminar Usuario (Protegido - Solo Admin)

**DELETE** `/users/{id}`

```bash
curl -X DELETE http://localhost:5000/users/507f1f77bcf86cd799439012 \
  -H "Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
```

**Respuesta exitosa (200):**
```json
{
  "message": "User deleted successfully"
}
```

### 7. Estado de la Aplicación (Público)

**GET** `/health`

```bash
curl -X GET http://localhost:5000/health
```

**Respuesta (200):**
```json
{
  "status": "healthy",
  "timestamp": "2024-01-15T12:00:00.000Z"
}
```

## Ejemplos con PowerShell

### Registrar Usuario
```powershell
$body = @{
    username = "test_user"
    password = "TestPassword123"
    roles = @("user")
} | ConvertTo-Json

Invoke-RestMethod -Uri "http://localhost:5000/register" -Method POST -Body $body -ContentType "application/json"
```

### Login y Obtener Token
```powershell
$loginBody = @{
    username = "demo"
    password = "demo123"
} | ConvertTo-Json

$response = Invoke-RestMethod -Uri "http://localhost:5000/login" -Method POST -Body $loginBody -ContentType "application/json"
$token = $response.token

# Usar el token para llamadas autenticadas
$headers = @{
    "Authorization" = "Bearer $token"
}

Invoke-RestMethod -Uri "http://localhost:5000/users" -Method GET -Headers $headers
```

## Ejemplos con JavaScript (Node.js)

### Cliente JavaScript
```javascript
const axios = require('axios');

const API_BASE = 'http://localhost:5000';

// Registrar usuario
async function registerUser() {
    try {
        const response = await axios.post(`${API_BASE}/register`, {
            username: 'js_user',
            password: 'JsPassword123',
            roles: ['user']
        });
        console.log('Usuario registrado:', response.data);
    } catch (error) {
        console.error('Error:', error.response?.data);
    }
}

// Login
async function login() {
    try {
        const response = await axios.post(`${API_BASE}/login`, {
            username: 'demo',
            password: 'demo123'
        });
        return response.data.token;
    } catch (error) {
        console.error('Error de login:', error.response?.data);
        return null;
    }
}

// Listar usuarios (con token)
async function listUsers(token) {
    try {
        const response = await axios.get(`${API_BASE}/users`, {
            headers: { 'Authorization': `Bearer ${token}` }
        });
        console.log('Usuarios:', response.data);
    } catch (error) {
        console.error('Error:', error.response?.data);
    }
}

// Ejecutar ejemplos
async function runExamples() {
    await registerUser();
    const token = await login();
    if (token) {
        await listUsers(token);
    }
}

runExamples();
```

## Códigos de Error Comunes

| Código | Descripción |
|--------|-------------|
| 200 | OK - Operación exitosa |
| 201 | Created - Recurso creado exitosamente |
| 400 | Bad Request - Datos de entrada inválidos |
| 401 | Unauthorized - Token inválido o ausente |
| 403 | Forbidden - Sin permisos para la operación |
| 404 | Not Found - Recurso no encontrado |
| 409 | Conflict - Recurso ya existe |
| 500 | Internal Server Error - Error del servidor |

## Validaciones de Entrada

### Username
- Requerido
- 3-50 caracteres
- Solo letras, números y guiones bajos

### Password
- Requerido
- Mínimo 6 caracteres
- Debe contener al menos:
  - Una letra mayúscula
  - Una letra minúscula
  - Un número

### Roles
- Array de strings
- Valores comunes: "user", "admin"
