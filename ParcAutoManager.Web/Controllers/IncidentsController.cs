using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParcAutoManager.Web.Models;
using ParcAutoManager.Web.Services;
using System.Security.Claims;

namespace ParcAutoManager.Web.Controllers;

[Authorize]
public class IncidentsController : Controller
{
    private readonly EntretienIncidentService _service;
    private readonly VehiculeService _vehiculeService;

    public IncidentsController(EntretienIncidentService service, VehiculeService vehiculeService)
    {
        _service = service;
        _vehiculeService = vehiculeService;
    }

    private int GetCurrentUserId()
    {
        var idClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(idClaim, out var id) ? id : 0;
    }

    private bool IsManager => User.IsInRole("Administrateur") || User.IsInRole("Responsable");

    // GET: /Incidents
    public async Task<IActionResult> Index()
    {
        var incidents = IsManager
            ? await _service.GetAllIncidentsAsync()
            : await _service.GetAllIncidentsAsync(); // L'employé voit ses propres incidents (filtré dans la vue)
        
        var model = new IncidentsIndexViewModel
        {
            Incidents = incidents,
            SuccessMessage = TempData["SuccessMessage"] as string
        };
        return View(model);
    }

    // GET: /Incidents/Create
    public async Task<IActionResult> Create()
    {
        var model = new IncidentCreateViewModel
        {
            Vehicules = await _vehiculeService.GetAllVehiculesAsync(onlyActive: true)
        };
        return View(model);
    }

    // POST: /Incidents/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(IncidentCreateViewModel model)
    {
        model.Vehicules = await _vehiculeService.GetAllVehiculesAsync(onlyActive: true);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var incident = await _service.CreateIncidentAsync(model, GetCurrentUserId());
        if (incident != null)
        {
            TempData["SuccessMessage"] = "Incident déclaré avec succès.";
            return RedirectToAction(nameof(Index));
        }
        ModelState.AddModelError(string.Empty, "Erreur lors de la déclaration.");
        return View(model);
    }

    // GET: /Incidents/Edit/5
    [Authorize(Policy = "Responsable")]
    public async Task<IActionResult> Edit(int id)
    {
        var incident = await _service.GetIncidentByIdAsync(id);
        if (incident == null)
        {
            return NotFound();
        }
        var model = new IncidentEditViewModel
        {
            Id = incident.Id,
            Priorite = incident.Priorite,
            Statut = incident.Statut,
            Description = incident.Description
        };
        return View(model);
    }

    // POST: /Incidents/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "Responsable")]
    public async Task<IActionResult> Edit(int id, IncidentEditViewModel model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        await _service.UpdateIncidentAsync(model, GetCurrentUserId());
        TempData["SuccessMessage"] = "Incident mis à jour.";
        return RedirectToAction(nameof(Index));
    }
}
