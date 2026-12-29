using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParcAutoManager.Web.Models;
using ParcAutoManager.Web.Services;
using System.Security.Claims;

namespace ParcAutoManager.Web.Controllers;

[Authorize(Policy = "Responsable")]
public class EntretiensController : Controller
{
    private readonly EntretienIncidentService _service;
    private readonly VehiculeService _vehiculeService;

    public EntretiensController(EntretienIncidentService service, VehiculeService vehiculeService)
    {
        _service = service;
        _vehiculeService = vehiculeService;
    }

    // GET: /Entretiens
    public async Task<IActionResult> Index()
    {
        var model = new EntretiensIndexViewModel
        {
            Entretiens = await _service.GetAllEntretiensAsync(),
            Vehicules = await _vehiculeService.GetAllVehiculesAsync(),
            Alertes = await _service.GetAlertesAsync()
        };
        return View(model);
    }

    // GET: /Entretiens/Create
    public async Task<IActionResult> Create()
    {
        var model = new EntretienCreateViewModel
        {
            Vehicules = await _vehiculeService.GetAllVehiculesAsync(onlyActive: true)
        };
        return View(model);
    }

    // POST: /Entretiens/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EntretienCreateViewModel model)
    {
        model.Vehicules = await _vehiculeService.GetAllVehiculesAsync(onlyActive: true);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var entretien = await _service.CreateEntretienAsync(model);
        if (entretien != null)
        {
            TempData["SuccessMessage"] = "Entretien enregistré avec succès.";
            if (model.ImmobiliseVehicule)
            {
                TempData["SuccessMessage"] += " Le véhicule a été mis en maintenance.";
            }
            return RedirectToAction(nameof(Index));
        }
        ModelState.AddModelError(string.Empty, "Erreur lors de l'enregistrement.");
        return View(model);
    }
}
