// init.js - crea una colección users con un usuario de prueba (contraseña hasheada)
// Nota: En producción, las contraseñas deben ser hasheadas por la aplicación
// Este es solo un ejemplo para pruebas

db = db.getSiblingDB('retodb');

// Crear usuario admin con contraseña hasheada (demo123 hasheada con BCrypt)
// El hash generado corresponde a la contraseña "demo123" con salt 12
var adminUser = {
    Username: 'demo',
    PasswordHash: '$2a$12$LQv3c1yqBWVHxkd0LHAkCOYz6TtxMQJqhN8/LewdBPj4J/HS.iK8i', // demo123
    Roles: ['admin'],
    CreatedAt: new Date(),
    IsActive: true
};

db.users.insertOne(adminUser);

print('Usuario demo creado con contraseña hasheada');
print('Username: demo');
print('Password: demo123 (hasheada en la base de datos)');
