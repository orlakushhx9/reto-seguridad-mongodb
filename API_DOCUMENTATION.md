# 🚀 API REST - Reto de Seguridad

## 📋 **Descripción**
API REST segura implementada en .NET 7 con MongoDB, JWT y principios de seguridad aplicados.

## 🛠️ **Tecnologías Utilizadas**
- **.NET 7** - Framework principal
- **MongoDB** - Base de datos NoSQL
- **JWT** - Autenticación y autorización
- **BCrypt** - Hash de contraseñas
- **Swagger** - Documentación de API

## 🔐 **Características de Seguridad Implementadas**

### ✅ **Autenticación y Autorización**
- **JWT Tokens** - Autenticación stateless
- **BCrypt** - Hash seguro de contraseñas
- **Roles y Permisos** - Control de acceso basado en roles
- **Validación de Tokens** - Verificación de firma y expiración

### ✅ **Protección de Datos**
- **Contraseñas Hasheadas** - Nunca se almacenan en texto plano
- **Soft Delete** - Los usuarios se marcan como inactivos, no se eliminan
- **Validación de Entrada** - Sanitización de datos de entrada
- **Logging Seguro** - Registro de eventos sin exponer datos sensibles

### ✅ **Principios de Seguridad**
- **Principio de Menor Privilegio** - Usuarios solo pueden acceder a sus propios datos
- **Defensa en Profundidad** - Múltiples capas de seguridad
- **Fail Securely** - Manejo seguro de errores
- **Validación de Sesión** - Verificación de autenticación en cada endpoint

## 🌐 **Endpoints de la API**

### **Endpoints Públicos**

#### `GET /health`
- **Descripción**: Verificar el estado de la API
- **Respuesta**: Estado de salud y timestamp

#### `POST /register`
- **Descripción**: Registrar un nuevo usuario
- **Body**:
```json
{
  "username": "usuario123",
  "password": "contraseña123",
  "roles": ["user"]
}
```
- **Respuesta**: Usuario creado (sin contraseña)

#### `POST /login`
- **Descripción**: Autenticarse y obtener token JWT
- **Body**:
```json
{
  "username": "usuario123",
  "password": "contraseña123"
}
```
- **Respuesta**: Token JWT para autenticación

### **Endpoints Protegidos** (Requieren JWT)

#### `GET /users`
- **Descripción**: Obtener lista de usuarios
- **Headers**: `Authorization: Bearer <token>`
- **Respuesta**: Lista de usuarios (sin contraseñas)

#### `GET /users/{id}`
- **Descripción**: Obtener usuario específico
- **Headers**: `Authorization: Bearer <token>`
- **Respuesta**: Usuario específico (sin contraseña)

#### `PUT /users/{username}/password`
- **Descripción**: Cambiar contraseña (solo propio usuario)
- **Headers**: `Authorization: Bearer <token>`
- **Body**:
```json
{
  "currentPassword": "contraseña_actual",
  "newPassword": "nueva_contraseña"
}
```

#### `DELETE /users/{id}`
- **Descripción**: Eliminar usuario (solo administradores)
- **Headers**: `Authorization: Bearer <token>`
- **Roles Requeridos**: `admin`

## 🔧 **Configuración**

### **Variables de Entorno**
```json
{
  "MongoDB": {
    "ConnectionString": "mongodb://localhost:27017",
    "DatabaseName": "retodb"
  },
  "Jwt": {
    "SecretKey": "tu-clave-secreta-super-segura",
    "Issuer": "RetoSeguridadAPI",
    "Audience": "RetoSeguridadAPI",
    "ExpirationHours": 24
  }
}
```

### **Configuración de Autentic
