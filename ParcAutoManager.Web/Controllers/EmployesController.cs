using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParcAutoManager.Web.Models;
using ParcAutoManager.Web.Services;
using System.Security.Claims;

namespace ParcAutoManager.Web.Controllers;

[Authorize(Policy = "Administrateur")]
public class EmployesController : Controller
{
    private readonly EmployeeService _employeeService;
    private readonly ILogger<EmployesController> _logger;

    public EmployesController(EmployeeService employeeService, ILogger<EmployesController> logger)
    {
        _employeeService = employeeService;
        _logger = logger;
    }

    private int GetCurrentUserId()
    {
        var idClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(idClaim, out var id) ? id : 0;
    }

    private string GetIpAddress()
    {
        return HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }

    // GET: /Employes
    public async Task<IActionResult> Index()
    {
        var employes = await _employeeService.GetAllEmployeesAsync();
        var model = new EmployeIndexViewModel
        {
            Employes = employes,
            SuccessMessage = TempData["SuccessMessage"] as string,
            TemporaryPassword = TempData["TemporaryPassword"] as string,
            TemporaryPasswordEmail = TempData["TemporaryPasswordEmail"] as string
        };
        return View(model);
    }

    // GET: /Employes/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: /Employes/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EmployeCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var (user, tempPassword) = await _employeeService.CreateEmployeeAsync(
                model, GetCurrentUserId(), GetIpAddress());

            if (user != null)
            {
                TempData["SuccessMessage"] = $"Employé '{user.Prenom} {user.Nom}' créé avec succès.";
                TempData["TemporaryPassword"] = tempPassword;
                TempData["TemporaryPasswordEmail"] = user.Email;
                return RedirectToAction(nameof(Index));
            }
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la création d'un employé");
            ModelState.AddModelError(string.Empty, "Une erreur est survenue lors de la création.");
        }

        return View(model);
    }

    // GET: /Employes/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var employe = await _employeeService.GetEmployeeByIdAsync(id);
        if (employe == null)
        {
            return NotFound();
        }

        var model = new EmployeEditViewModel
        {
            Id = employe.Id,
            Nom = employe.Nom,
            Prenom = employe.Prenom,
            Email = employe.Email,
            Role = employe.Role,
            Actif = employe.Actif
        };
        return View(model);
    }

    // POST: /Employes/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EmployeEditViewModel model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var success = await _employeeService.UpdateEmployeeAsync(
                model, GetCurrentUserId(), GetIpAddress());

            if (success)
            {
                TempData["SuccessMessage"] = $"Employé '{model.Prenom} {model.Nom}' modifié avec succès.";
                return RedirectToAction(nameof(Index));
            }
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la modification d'un employé");
            ModelState.AddModelError(string.Empty, "Une erreur est survenue lors de la modification.");
        }

        return View(model);
    }

    // GET: /Employes/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var employe = await _employeeService.GetEmployeeByIdAsync(id);
        if (employe == null)
        {
            return NotFound();
        }

        var reservations = await _employeeService.GetEmployeeReservationsAsync(id);
        var incidents = await _employeeService.GetEmployeeIncidentsAsync(id);

        var model = new EmployeDetailsViewModel
        {
            Employe = employe,
            Reservations = reservations,
            Incidents = incidents
        };
        return View(model);
    }

    // POST: /Employes/ToggleActive/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id, bool actif)
    {
        try
        {
            var success = await _employeeService.ToggleActiveAsync(
                id, actif, GetCurrentUserId(), GetIpAddress());

            if (success)
            {
                var action = actif ? "réactivé" : "désactivé";
                TempData["SuccessMessage"] = $"Employé {action} avec succès.";
            }
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du changement de statut");
            TempData["ErrorMessage"] = "Une erreur est survenue.";
        }

        return RedirectToAction(nameof(Index));
    }

    // GET: /Employes/ResetPassword/5
    public async Task<IActionResult> ResetPassword(int id)
    {
        var employe = await _employeeService.GetEmployeeByIdAsync(id);
        if (employe == null)
        {
            return NotFound();
        }

        var model = new ResetPasswordViewModel
        {
            UserId = employe.Id,
            NomComplet = $"{employe.Prenom} {employe.Nom}"
        };
        return View(model);
    }

    // POST: /Employes/ResetPassword/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        try
        {
            var tempPassword = await _employeeService.ResetPasswordAsync(
                model.UserId, GetCurrentUserId(), GetIpAddress());

            TempData["SuccessMessage"] = $"Mot de passe réinitialisé pour '{model.NomComplet}'.";
            TempData["TemporaryPassword"] = tempPassword;
            TempData["TemporaryPasswordEmail"] = model.NomComplet;
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la réinitialisation du mot de passe");
            TempData["ErrorMessage"] = "Une erreur est survenue lors de la réinitialisation.";
            return RedirectToAction(nameof(Index));
        }
    }
}
