using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using MongoDB.Driver;
using RetoSeguridadConsole.Models;
using RetoSeguridadConsole.Repositories;
using RetoSeguridadConsole.Services;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace RetoSeguridadConsole
{
    class Program
    {
        static async Task Main(string[] args)
        {
            try
            {
                Console.WriteLine("Iniciando aplicación segura...");

                // Configurar host con inyección de dependencias
                var host = CreateHostBuilder(args).Build();
                
                // Obtener servicios
                var userRepository = host.Services.GetRequiredService<IUserRepository>();
                var logger = host.Services.GetRequiredService<ILogger<Program>>();

                // Nota: La API REST se puede implementar como un proyecto separado
                // Por ahora, la aplicación de consola está funcionando correctamente
                Console.WriteLine("Aplicación de consola iniciada correctamente.");
                Console.WriteLine("Para usar la API REST, ejecute el proyecto API por separado.");

                // Interfaz de consola mejorada
                await RunConsoleInterface(userRepository, logger);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error crítico: {ex.Message}");
                Console.WriteLine("Verifique la configuración de MongoDB y las variables de entorno.");
            }
        }

        private static IHostBuilder CreateHostBuilder(string[] args) =>
            Host.CreateDefaultBuilder(args)
                .ConfigureAppConfiguration((context, config) =>
                {
                    // Configurar user secrets para desarrollo
                    if (context.HostingEnvironment.IsDevelopment())
                    {
                        config.AddUserSecrets<Program>();
                    }
                })
                .ConfigureServices((context, services) =>
                {
                    // Configuración de MongoDB
                    var mongoConnectionString = context.Configuration["MongoDB:ConnectionString"] 
                        ?? "mongodb://localhost:27017";
                    
                    var databaseName = context.Configuration["MongoDB:DatabaseName"] ?? "retodb";

                    // Registrar MongoClient como singleton
                    services.AddSingleton<IMongoClient>(provider =>
                    {
                        var settings = MongoClientSettings.FromConnectionString(mongoConnectionString);
                        settings.ServerSelectionTimeout = TimeSpan.FromSeconds(5);
                        return new MongoClient(settings);
                    });

                    services.AddSingleton<IMongoDatabase>(provider =>
                    {
                        var client = provider.GetRequiredService<IMongoClient>();
                        return client.GetDatabase(databaseName);
                    });

                    // Registrar servicios
                    services.AddScoped<IUserRepository, UserRepository>();
                    services.AddScoped<IAuthService, AuthService>();
                    services.AddScoped<IJwtService, JwtService>();

                    // Configurar logging
                    services.AddLogging(builder =>
                    {
                        builder.AddConsole();
                        builder.SetMinimumLevel(LogLevel.Information);
                    });
                });

        private static async Task RunConsoleInterface(IUserRepository userRepository, ILogger<Program> logger)
        {
            while (true)
            {
                Console.WriteLine("\n=== Gestión de Usuarios Segura ===");
                Console.WriteLine("1. Crear usuario");
                Console.WriteLine("2. Listar usuarios");
                Console.WriteLine("3. Buscar usuario");
                Console.WriteLine("4. Salir");
                Console.Write("Seleccione una opción: ");

                var option = Console.ReadLine();

                try
                {
                    switch (option)
                    {
                        case "1":
                            await CreateUser(userRepository, logger);
                            break;
                        case "2":
                            await ListUsers(userRepository, logger);
                            break;
                        case "3":
                            await SearchUser(userRepository, logger);
                            break;
                        case "4":
                            Console.WriteLine("Saliendo...");
                            return;
                        default:
                            Console.WriteLine("Opción inválida.");
                            break;
                    }
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Error en la interfaz de consola");
                    Console.WriteLine($"Error: {ex.Message}");
                }
            }
        }

        private static async Task CreateUser(IUserRepository userRepository, ILogger<Program> logger)
        {
            Console.Write("Username: ");
            var username = Console.ReadLine()?.Trim();
            
            if (string.IsNullOrEmpty(username))
            {
                Console.WriteLine("Username no puede estar vacío.");
                return;
            }

            Console.Write("Password: ");
            var password = ReadPassword();
            
            if (string.IsNullOrEmpty(password))
            {
                Console.WriteLine("Password no puede estar vacío.");
                return;
            }

            try
            {
                var userDto = new CreateUserDto
                {
                    Username = username,
                    Password = password,
                    Roles = new List<string> { "user" }
                };

                // Validar DTO
                var validationContext = new ValidationContext(userDto);
                var validationResults = new List<ValidationResult>();
                
                if (!Validator.TryValidateObject(userDto, validationContext, validationResults, true))
                {
                    Console.WriteLine("Errores de validación:");
                    foreach (var error in validationResults)
                    {
                        Console.WriteLine($"- {error.ErrorMessage}");
                    }
                    return;
                }

                var user = await userRepository.CreateUserAsync(userDto);
                Console.WriteLine($"Usuario creado exitosamente: {user.Username}");
                logger.LogInformation("Usuario creado desde consola: {Username}", username);
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("already exists"))
            {
                Console.WriteLine("Error: El username ya existe.");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error creando usuario: {Username}", username);
                Console.WriteLine($"Error creando usuario: {ex.Message}");
            }
        }

        private static async Task ListUsers(IUserRepository userRepository, ILogger<Program> logger)
        {
            try
            {
                var users = await userRepository.GetAllUsersAsync();
                
                if (!users.Any())
                {
                    Console.WriteLine("No hay usuarios registrados.");
                    return;
                }

                Console.WriteLine("\nUsuarios registrados:");
                Console.WriteLine("ID\t\tUsername\tRoles\t\tCreado");
                Console.WriteLine("--\t\t--------\t-----\t\t------");
                
                foreach (var user in users)
                {
                    Console.WriteLine($"{user.Id}\t{user.Username}\t\t{string.Join(",", user.Roles)}\t\t{user.CreatedAt:yyyy-MM-dd}");
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error listando usuarios");
                Console.WriteLine($"Error listando usuarios: {ex.Message}");
            }
        }

        private static async Task SearchUser(IUserRepository userRepository, ILogger<Program> logger)
        {
            Console.Write("Username a buscar: ");
            var username = Console.ReadLine()?.Trim();
            
            if (string.IsNullOrEmpty(username))
            {
                Console.WriteLine("Username no puede estar vacío.");
                return;
            }

            try
            {
                var user = await userRepository.GetUserByUsernameAsync(username);
                
                if (user == null)
                {
                    Console.WriteLine("Usuario no encontrado.");
                    return;
                }

                Console.WriteLine($"\nUsuario encontrado:");
                Console.WriteLine($"ID: {user.Id}");
                Console.WriteLine($"Username: {user.Username}");
                Console.WriteLine($"Roles: {string.Join(", ", user.Roles)}");
                Console.WriteLine($"Creado: {user.CreatedAt:yyyy-MM-dd HH:mm:ss}");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error buscando usuario: {Username}", username);
                Console.WriteLine($"Error buscando usuario: {ex.Message}");
            }
        }

        private static string ReadPassword()
        {
            var password = "";
            ConsoleKeyInfo key;
            
            do
            {
                key = Console.ReadKey(true);
                
                if (key.Key != ConsoleKey.Backspace && key.Key != ConsoleKey.Enter)
                {
                    password += key.KeyChar;
                    Console.Write("*");
                }
                else if (key.Key == ConsoleKey.Backspace && password.Length > 0)
                {
                    password = password[0..^1];
                    Console.Write("\b \b");
                }
            }
            while (key.Key != ConsoleKey.Enter);
            
            Console.WriteLine();
            return password;
        }
    }
}
