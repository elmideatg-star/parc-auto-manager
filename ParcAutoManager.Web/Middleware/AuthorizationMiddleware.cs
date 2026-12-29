using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using ParcAutoManager.Web.Services;

namespace ParcAutoManager.Web.Middleware;

/// <summary>
/// Middleware qui vérifie les droits utilisateur à chaque requête
/// </summary>
public class AuthorizationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AuthorizationMiddleware> _logger;

    // Routes accessibles sans authentification
    private static readonly string[] PublicRoutes =
    {
        "/Auth/Login",
        "/Auth/Setup",
        "/Auth/AccessDenied",
        "/sante",
        "/css/",
        "/js/",
        "/lib/"
    };

    public AuthorizationMiddleware(RequestDelegate next, ILogger<AuthorizationMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, AuthService authService, DatabaseService db)
    {
        var path = context.Request.Path.Value?.ToLowerInvariant() ?? "";

        // Laisser passer les routes publiques
        if (PublicRoutes.Any(route => path.StartsWith(route)))
        {
            await _next(context);
            return;
        }

        // Vérifier si l'utilisateur est authentifié
        if (context.User.Identity?.IsAuthenticated != true)
        {
            if (context.Request.Path.StartsWithSegments("/Auth"))
            {
                await _next(context);
                return;
            }

            context.Response.Redirect("/Auth/Login");
            return;
        }

        // Récupérer l'ID utilisateur et revérifier le compte à chaque requête
        var userIdClaim = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userIdClaim == null || !int.TryParse(userIdClaim, out var userId))
        {
            context.Response.Redirect("/Auth/Login");
            return;
        }

        var user = await authService.GetUserByIdAsync(userId);
        if (user == null || !user.Actif)
        {
            // Compte désactivé ou inexistant - déconnecter immédiatement
            await context.SignOutAsync();
            context.Response.Redirect("/Auth/Login");
            return;
        }

        // Mettre à jour les claims avec les infos à jour
        var identity = context.User.Identity as ClaimsIdentity;
        if (identity != null)
        {
            var roleClaim = identity.FindFirst(ClaimTypes.Role);
            if (roleClaim != null)
            {
                identity.RemoveClaim(roleClaim);
            }
            identity.AddClaim(new Claim(ClaimTypes.Role, user.Role));
        }

        await _next(context);
    }
}

/// <summary>
/// Extension pour ajouter le middleware
/// </summary>
public static class AuthorizationMiddlewareExtensions
{
    public static IApplicationBuilder UseCustomAuthorization(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<AuthorizationMiddleware>();
    }
}
