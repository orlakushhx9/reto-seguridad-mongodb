using System.Security.Claims;
using RetoSeguridadConsole.Services;
using Microsoft.AspNetCore.Http; // Para HttpContext
using System.Threading.Tasks; // Para Task
using Microsoft.AspNetCore.Builder; // Para IApplicationBuilder

namespace RetoSeguridadConsole.Middleware
{
    public class JwtMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IJwtService _jwtService;

        public JwtMiddleware(RequestDelegate next, IJwtService jwtService)
        {
            _next = next;
            _jwtService = jwtService;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var token = context.Request.Headers["Authorization"].FirstOrDefault()?.Split(" ").Last();

            if (token != null)
            {
                try
                {
                    var principal = _jwtService.ValidateToken(token);
                    if (principal != null)
                    {
                        context.User = principal;
                    }
                }
                catch (Exception ex)
                {
                    // Log the error for debugging
                    var logger = context.RequestServices.GetService<ILogger<JwtMiddleware>>();
                    logger?.LogWarning("JWT validation failed: {Error}", ex.Message);
                }
            }

            await _next(context);
        }
    }

    public static class JwtMiddlewareExtensions
    {
        public static IApplicationBuilder UseJwtMiddleware(this IApplicationBuilder builder)
        {
            return builder.UseMiddleware<JwtMiddleware>();
        }
    }
}
