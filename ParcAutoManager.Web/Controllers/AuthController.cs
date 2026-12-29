using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using ParcAutoManager.Web.Models;
using ParcAutoManager.Web.Services;

namespace ParcAutoManager.Web.Controllers;

public class AuthController : Controller
{
    private readonly AuthService _authService;
    private readonly DatabaseService _db;
    private readonly ILogger<AuthController> _logger;

    public AuthController(AuthService authService, DatabaseService db, ILogger<AuthController> logger)
    {
        _authService = authService;
        _db = db;
        _logger = logger;
    }

    // GET: /Auth/Login
    [HttpGet]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        // Vérifier si un administrateur existe déjà
        var hasAdmin = await HasExistingAdminAsync();
        if (!hasAdmin)
        {
            return RedirectToAction(nameof(Setup));
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    // POST: /Auth/Login
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var user = await _authService.LoginAsync(model.Email, model.Password, ipAddress);

        if (user == null)
        {
            ModelState.AddModelError(string.Empty, "Email ou mot de passe incorrect, ou compte bloqué.");
            return View(model);
        }

        // Si c'est un mot de passe provisoire, forcer le changement
        if (user.MotDePasseProvisoire)
        {
            HttpContext.Session.SetInt32("TempUserId", user.Id);
            return RedirectToAction(nameof(ChangePassword), new { force = true });
        }

        await SignInAsync(user, model.RememberMe);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    // GET: /Auth/Setup
    [HttpGet]
    public async Task<IActionResult> Setup()
    {
        var hasAdmin = await HasExistingAdminAsync();
        if (hasAdmin)
        {
            return RedirectToAction(nameof(Login));
        }

        // Vérifier que la requête vient de localhost
        var isLocalhost = HttpContext.Connection.RemoteIpAddress?.Equals(System.Net.IPAddress.Loopback) == true;
        if (!isLocalhost)
        {
            return Forbid();
        }

        return View();
    }

    // POST: /Auth/Setup
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Setup(CreateFirstAdminViewModel model)
    {
        var isLocalhost = HttpContext.Connection.RemoteIpAddress?.Equals(System.Net.IPAddress.Loopback) == true;
        if (!isLocalhost)
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var user = await _authService.CreateFirstAdminAsync(
                model.Nom, model.Prenom, model.Email, model.Password, isLocalhost);

            if (user != null)
            {
                await SignInAsync(user, false);
                return RedirectToAction("Index", "Home");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la création du premier administrateur");
            ModelState.AddModelError(string.Empty, ex.Message);
        }

        return View(model);
    }

    // GET: /Auth/ChangePassword
    [HttpGet]
    public IActionResult ChangePassword(bool force = false)
    {
        if (force)
        {
            ViewData["ForceChange"] = true;
        }
        return View();
    }

    // POST: /Auth/ChangePassword
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model, bool force = false)
    {
        if (!ModelState.IsValid)
        {
            if (force) ViewData["ForceChange"] = true;
            return View(model);
        }

        int userId;
        if (force)
        {
            var tempUserId = HttpContext.Session.GetInt32("TempUserId");
            if (tempUserId == null)
            {
                return RedirectToAction(nameof(Login));
            }
            userId = tempUserId.Value;
        }
        else
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userIdClaim == null || !int.TryParse(userIdClaim, out userId))
            {
                return RedirectToAction(nameof(Login));
            }
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        try
        {
            var success = await _authService.ChangePasswordAsync(
                userId, model.CurrentPassword, model.NewPassword, ipAddress);

            if (!success)
            {
                ModelState.AddModelError(string.Empty, "Le mot de passe actuel est incorrect.");
                if (force) ViewData["ForceChange"] = true;
                return View(model);
            }

            if (force)
            {
                HttpContext.Session.Remove("TempUserId");
                var user = await _authService.GetUserByIdAsync(userId);
                if (user != null)
                {
                    await SignInAsync(user, false);
                }
                return RedirectToAction("Index", "Home");
            }

            TempData["SuccessMessage"] = "Mot de passe modifié avec succès.";
            return RedirectToAction("Index", "Home");
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            if (force) ViewData["ForceChange"] = true;
            return View(model);
        }
    }

    // POST: /Auth/Logout
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    // GET: /Auth/AccessDenied
    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }

    private async Task<bool> HasExistingAdminAsync()
    {
        var admin = await _db.QueryFirstOrDefaultAsync(
            "SELECT Id FROM utilisateurs WHERE Role = 'Administrateur' LIMIT 1",
            reader => (int?)reader.GetInt32(0)
        );
        return admin.HasValue;
    }

    private async Task SignInAsync(Utilisateur user, bool rememberMe)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, $"{user.Prenom} {user.Nom}"),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim("Nom", user.Nom),
            new Claim("Prenom", user.Prenom)
        };

        var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var claimsPrincipal = new ClaimsPrincipal(claimsIdentity);

        var authProperties = new AuthenticationProperties
        {
            IsPersistent = rememberMe,
            ExpiresUtc = rememberMe ? DateTimeOffset.UtcNow.AddDays(7) : DateTimeOffset.UtcNow.AddHours(8)
        };

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            claimsPrincipal,
            authProperties);
    }
}
