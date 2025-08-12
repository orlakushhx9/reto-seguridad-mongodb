# Enunciado: Reto Avanzado — App consola en C# con MongoDB y API

## Resumen
Construir una aplicación consola para gestionar usuarios y productos, que guarde datos en MongoDB y exponga una API mínima REST. El código base incluido contiene errores lógicos, malas prácticas y vulnerabilidades (contraseñas en texto plano, secretos hardcodeados, manejo de excepciones pobre, llamadas bloqueantes, etc.). Los estudiantes deben detectar, explicar y corregir los problemas, aplicando principios de codificación segura.

## Objetivos de aprendizaje
- Aplicar principios de codificación segura: hashing de contraseñas, validación de entrada, gestión de secretos, JWT, manejo de errores.
- Usar MongoDB de forma asíncrona y mediante inyección de dependencias.
- Diseñar una API segura con minimal APIs y proteger endpoints.
- Detectar y arreglar bugs lógicos presentes en el código base.

## Requisitos mínimos de entrega
- Código corregido en un repositorio.
- Documento (README) que explique cada vulnerabilidad y la corrección.
- Tests básicos automatizados.
- Script/instrucciones para levantar MongoDB con datos de prueba.

## Vulnerabilidades/Bugs intencionales a encontrar (ejemplos)
1. Secretos hardcodeados (cadena de conexión en `Program.cs`).
2. Contraseñas almacenadas en texto plano.
3. Login que devuelve token estático.
4. Endpoints que devuelven objetos `User` con `Password`.
5. Uso síncrono y bloqueante en llamadas a la base de datos.
6. Creación de `MongoClient` repetida y sin DI.
7. Bug lógico en `UpdatePassword` (filtro mal formado).
8. CORS abierto y falta de HTTPS.
9. Falta de validación de inputs.
10. Ausencia de rate-limiting y protección contra fuerza bruta.

## Tareas
1. Eliminar secretos del código (variables de entorno o user-secrets).
2. Implementar hashing seguro (bcrypt/Argon2/PBKDF2).
3. Implementar JWT con clave en variable de entorno.
4. Usar DTOs para respuestas (no exponer `Password`).
5. Reescribir acceso a MongoDB con inyección de dependencias y async.
6. Corregir `UpdatePassword`.
7. Añadir pruebas unitarias y/o de integración.
8. (Opcional) Contenerizar la app y orquestarla con docker-compose.

## Rúbrica (sugerida)
- Detección y documentación: 25%
- Corrección técnica: 35%
- Implementación de seguridad: 25%
- Tests y documentación: 10%
- Bonus (Docker, CI): +5%

## Pistas
- Usa `AddSingleton` para `MongoClient`.
- Hashea contraseñas con bibliotecas probadas.
- No devuelvas modelos de dominio con datos sensibles.
- Usa `FindAsync`, `InsertOneAsync`, `UpdateOneAsync`.
