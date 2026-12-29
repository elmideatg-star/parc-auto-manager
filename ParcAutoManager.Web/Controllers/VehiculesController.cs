using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParcAutoManager.Web.Models;
using ParcAutoManager.Web.Services;
using System.Security.Claims;

namespace ParcAutoManager.Web.Controllers;

[Authorize(Policy = "Responsable")]
public class VehiculesController : Controller
{
    private readonly VehiculeService _vehiculeService;
    private readonly ILogger<VehiculesController> _logger;

    public VehiculesController(VehiculeService vehiculeService, ILogger<VehiculesController> logger)
    {
        _vehiculeService = vehiculeService;
        _logger = logger;
    }

    // GET: /Vehicules
    public async Task<IActionResult> Index()
    {
        var vehicules = await _vehiculeService.GetAllVehiculesAsync();
        var model = new VehiculeIndexViewModel
        {
            Vehicules = vehicules,
            SuccessMessage = TempData["SuccessMessage"] as string
        };
        return View(model);
    }

    // GET: /Vehicules/Create
    [Authorize(Policy = "Administrateur")]
    public IActionResult Create()
    {
        return View();
    }

    // POST: /Vehicules/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "Administrateur")]
    public async Task<IActionResult> Create(VehiculeCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            string? photoPath = null;
            if (model.Photo != null)
            {
                photoPath = await _vehiculeService.SavePhotoAsync(model.Photo);
            }

            var (vehicule, error) = await _vehiculeService.CreateVehiculeAsync(model, photoPath ?? "");

            if (error != null)
            {
                ModelState.AddModelError(string.Empty, error);
                return View(model);
            }

            TempData["SuccessMessage"] = $"Véhicule '{vehicule?.Marque} {vehicule?.Modele}' créé avec succès.";
            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la création d'un véhicule");
            ModelState.AddModelError(string.Empty, "Une erreur est survenue.");
            return View(model);
        }
    }

    // GET: /Vehicules/Edit/5
    [Authorize(Policy = "Administrateur")]
    public async Task<IActionResult> Edit(int id)
    {
        var vehicule = await _vehiculeService.GetVehiculeByIdAsync(id);
        if (vehicule == null)
        {
            return NotFound();
        }

        var model = new VehiculeEditViewModel
        {
            Id = vehicule.Id,
            Immatriculation = vehicule.Immatriculation,
            Marque = vehicule.Marque,
            Modele = vehicule.Modele,
            Annee = vehicule.Annee,
            Couleur = vehicule.Couleur,
            KilometrageActuel = vehicule.KilometrageActuel,
            Actif = vehicule.Actif,
            EnMaintenance = vehicule.EnMaintenance,
            PhotoPath = vehicule.PhotoPath
        };
        return View(model);
    }

    // POST: /Vehicules/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "Administrateur")]
    public async Task<IActionResult> Edit(int id, VehiculeEditViewModel model)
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
            string? newPhotoPath = null;
            if (model.Photo != null)
            {
                newPhotoPath = await _vehiculeService.SavePhotoAsync(model.Photo);
            }

            var (success, error) = await _vehiculeService.UpdateVehiculeAsync(model, newPhotoPath);

            if (!success)
            {
                ModelState.AddModelError(string.Empty, error ?? "Erreur inconnue");
                return View(model);
            }

            TempData["SuccessMessage"] = "Véhicule modifié avec succès.";
            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    // GET: /Vehicules/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var vehicule = await _vehiculeService.GetVehiculeByIdAsync(id);
        if (vehicule == null)
        {
            return NotFound();
        }

        var reservations = await _vehiculeService.GetVehiculeReservationsAsync(id);
        var entretiens = await _vehiculeService.GetVehiculeEntretiensAsync(id);
        var incidents = await _vehiculeService.GetVehiculeIncidentsAsync(id);

        var model = new VehiculeDetailsViewModel
        {
            Vehicule = vehicule,
            Reservations = reservations,
            Entretiens = entretiens,
            Incidents = incidents
        };
        return View(model);
    }

    // POST: /Vehicules/ToggleActive/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "Administrateur")]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var success = await _vehiculeService.ToggleActiveAsync(id);
        if (success)
        {
            TempData["SuccessMessage"] = "Statut du véhicule mis à jour.";
        }
        return RedirectToAction(nameof(Index));
    }

    // POST: /Vehicules/SetMaintenance/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetMaintenance(int id, bool enMaintenance)
    {
        await _vehiculeService.SetMaintenanceAsync(id, enMaintenance);
        TempData["SuccessMessage"] = enMaintenance ? "Véhicule mis en maintenance." : "Maintenance terminée.";
        return RedirectToAction(nameof(Index));
    }
}
