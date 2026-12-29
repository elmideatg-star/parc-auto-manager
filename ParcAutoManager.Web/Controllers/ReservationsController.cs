using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParcAutoManager.Web.Models;
using ParcAutoManager.Web.Services;
using System.Security.Claims;

namespace ParcAutoManager.Web.Controllers;

[Authorize]
public class ReservationsController : Controller
{
    private readonly ReservationService _reservationService;
    private readonly EmployeeService _employeeService;
    private readonly VehiculeService _vehiculeService;
    private readonly DatabaseService _db;
    private readonly ILogger<ReservationsController> _logger;

    public ReservationsController(
        ReservationService reservationService,
        EmployeeService employeeService,
        VehiculeService vehiculeService,
        DatabaseService db,
        ILogger<ReservationsController> logger)
    {
        _reservationService = reservationService;
        _employeeService = employeeService;
        _vehiculeService = vehiculeService;
        _db = db;
        _logger = logger;
    }

    private int GetCurrentUserId()
    {
        var idClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(idClaim, out var id) ? id : 0;
    }

    private bool IsManager => User.IsInRole("Administrateur") || User.IsInRole("Responsable");

    // GET: /Reservations
    public async Task<IActionResult> Index()
    {
        List<ReservationListItem> reservations;
        if (IsManager)
        {
            reservations = await _reservationService.GetAllReservationsAsync();
        }
        else
        {
            reservations = await _reservationService.GetMyReservationsAsync(GetCurrentUserId());
        }

        var model = new ReservationIndexViewModel
        {
            Reservations = reservations,
            SuccessMessage = TempData["SuccessMessage"] as string,
            ErrorMessage = TempData["ErrorMessage"] as string
        };
        return View(model);
    }

    // GET: /Reservations/MesReservations
    public async Task<IActionResult> MesReservations()
    {
        var reservations = await _reservationService.GetMyReservationsAsync(GetCurrentUserId());
        var model = new ReservationIndexViewModel { Reservations = reservations };
        return View("Index", model);
    }

    // GET: /Reservations/Create
    public async Task<IActionResult> Create()
    {
        var model = new ReservationCreateViewModel();
        await PopulateCreateViewModel(model);
        
        // Un employé réserve pour lui seul
        if (!IsManager)
        {
            model.EmployeId = GetCurrentUserId();
        }
        return View(model);
    }

    // POST: /Reservations/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ReservationCreateViewModel model)
    {
        // Un employé ne peut réserver que pour lui-même
        if (!IsManager && model. EmployeId != GetCurrentUserId())
        {
            ModelState.AddModelError(string.Empty, "Vous ne pouvez réserver que pour vous-même.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateCreateViewModel(model);
            return View(model);
        }

        var autoValidate = User.IsInRole("Administrateur") || User.IsInRole("Responsable");
        var (reservation, error) = await _reservationService.CreateReservationAsync(
            model, GetCurrentUserId(), autoValidate);

        if (error != null)
        {
            ModelState.AddModelError(string.Empty, error);
            await PopulateCreateViewModel(model);
            return View(model);
        }

        TempData["SuccessMessage"] = $"Réservation créée avec le statut '{reservation!.Statut}'.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Reservations/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var model = await _reservationService.GetReservationDetailsAsync(id);
        if (model.Reservation.Id == 0)
        {
            return NotFound();
        }

        // Un employé ne voit que ses propres réservations
        if (!IsManager && model.Reservation.EmployeId != GetCurrentUserId())
        {
            return Forbid();
        }

        return View(model);
    }

    // GET: /Reservations/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var reservation = await _reservationService.GetReservationByIdAsync(id);
        if (reservation == null)
        {
            return NotFound();
        }

        // Un employé ne peut modifier que ses propres réservations en attente
        if (!IsManager && (reservation.EmployeId != GetCurrentUserId() || reservation.Statut != "EnAttente"))
        {
            return Forbid();
        }

        var model = new ReservationEditViewModel
        {
            Id = reservation.Id,
            VehiculeId = reservation.VehiculeId,
            EmployeId = reservation.EmployeId,
            DateDebut = reservation.DateDebut,
            DateFin = reservation.DateFin,
            Motif = reservation.Motif,
            Destination = reservation.Destination,
            Commentaire = reservation.Commentaire,
            Statut = reservation.Statut
        };
        await PopulateEditViewModel(model);
        return View(model);
    }

    // POST: /Reservations/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ReservationEditViewModel model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        var existing = await _reservationService.GetReservationByIdAsync(id);
        if (existing == null)
        {
            return NotFound();
        }

        if (!IsManager && (existing.EmployeId != GetCurrentUserId() || existing.Statut != "EnAttente"))
        {
            return Forbid();
        }

        // Un employé ne peut pas changer l'employé
        if (!IsManager)
        {
            model.EmployeId = GetCurrentUserId();
        }

        if (!ModelState.IsValid)
        {
            await PopulateEditViewModel(model);
            return View(model);
        }

        var (success, error) = await _reservationService.UpdateReservationAsync(model, GetCurrentUserId());
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Erreur inconnue");
            await PopulateEditViewModel(model);
            return View(model);
        }

        TempData["SuccessMessage"] = "Réservation modifiée avec succès.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST: /Reservations/Validate/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "Responsable")]
    public async Task<IActionResult> Validate(int id)
    {
        var (success, error) = await _reservationService.ValidateReservationAsync(id, GetCurrentUserId());
        if (success)
        {
            TempData["SuccessMessage"] = "Réservation validée.";
        }
        else
        {
            TempData["ErrorMessage"] = error;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST: /Reservations/Refuse/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "Responsable")]
    public async Task<IActionResult> Refuse(int id, string motifRefus)
    {
        var (success, error) = await _reservationService.RefuseReservationAsync(id, GetCurrentUserId(), motifRefus ?? "");
        if (success)
        {
            TempData["SuccessMessage"] = "Réservation refusée.";
        }
        else
        {
            TempData["ErrorMessage"] = error;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST: /Reservations/Cancel/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var reservation = await _reservationService.GetReservationByIdAsync(id);
        if (reservation == null)
        {
            return NotFound();
        }

        if (!IsManager && reservation.EmployeId != GetCurrentUserId())
        {
            return Forbid();
        }

        var (success, error) = await _reservationService.CancelReservationAsync(id, GetCurrentUserId());
        if (success)
        {
            TempData["SuccessMessage"] = "Réservation annulée.";
        }
        else
        {
            TempData["ErrorMessage"] = error;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    // GET: /Reservations/Departure/5
    public async Task<IActionResult> Departure(int id)
    {
        var reservation = await _reservationService.GetReservationByIdAsync(id);
        if (reservation == null)
        {
            return NotFound();
        }

        if (!IsManager && reservation.EmployeId != GetCurrentUserId())
        {
            return Forbid();
        }

        if (reservation.Statut != "Validee")
        {
            TempData["ErrorMessage"] = "Seules les réservations validées peuvent faire l'objet d'un départ.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var vehicule = await _vehiculeService.GetVehiculeByIdAsync(reservation.VehiculeId);
        var model = new DepartureViewModel
        {
            ReservationId = id,
            KilometrageDepart = vehicule?.KilometrageActuel ?? 0,
            DateDepart = DateTime.Now
        };
        ViewData["Vehicule"] = vehicule;
        return View(model);
    }

    // POST: /Reservations/Departure/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Departure(DepartureViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var reservation = await _reservationService.GetReservationByIdAsync(model.ReservationId);
            var vehicule = await _vehiculeService.GetVehiculeByIdAsync(reservation?.VehiculeId ?? 0);
            ViewData["Vehicule"] = vehicule;
            return View(model);
        }

        var (success, error, _) = await _reservationService.RecordDepartureAsync(
            model.ReservationId, model.KilometrageDepart, model.DateDepart,
            model.EtatDepart, model.ObservationsDepart, GetCurrentUserId());

        if (!success)
        {
            TempData["ErrorMessage"] = error;
            return RedirectToAction(nameof(Departure), new { id = model.ReservationId });
        }

        TempData["SuccessMessage"] = "Départ enregistré avec succès.";
        return RedirectToAction(nameof(Details), new { id = model.ReservationId });
    }

    // GET: /Reservations/Return/5
    public async Task<IActionResult> Return(int id)
    {
        var reservation = await _reservationService.GetReservationByIdAsync(id);
        if (reservation == null)
        {
            return NotFound();
        }

        if (!IsManager && reservation.EmployeId != GetCurrentUserId())
        {
            return Forbid();
        }

        if (reservation.Statut != "Validee")
        {
            TempData["ErrorMessage"] = "Cette réservation n'est pas active.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var vehicule = await _vehiculeService.GetVehiculeByIdAsync(reservation.VehiculeId);
        var model = new ReturnViewModel
        {
            ReservationId = id,
            KilometrageRetour = vehicule?.KilometrageActuel ?? 0,
            DateRetour = DateTime.Now
        };
        ViewData["Vehicule"] = vehicule;
        return View(model);
    }

    // POST: /Reservations/Return/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Return(ReturnViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var reservation = await _reservationService.GetReservationByIdAsync(model.ReservationId);
            var vehicule = await _vehiculeService.GetVehiculeByIdAsync(reservation?.VehiculeId ?? 0);
            ViewData["Vehicule"] = vehicule;
            return View(model);
        }

        var (success, error, distance) = await _reservationService.RecordReturnAsync(
            model.ReservationId, model.KilometrageRetour, model.DateRetour,
            model.EtatRetour, model.ObservationsRetour, GetCurrentUserId());

        if (!success)
        {
            TempData["ErrorMessage"] = error;
            return RedirectToAction(nameof(Return), new { id = model.ReservationId });
        }

        if (error != null)
        {
            TempData["ErrorMessage"] = error;
        }
        else
        {
            TempData["SuccessMessage"] = $"Retour enregistré. Distance parcourue : {distance} km.";
        }
        return RedirectToAction(nameof(Details), new { id = model.ReservationId });
    }

    private async Task PopulateCreateViewModel(ReservationCreateViewModel model)
    {
        model.VehiculesDisponibles = await _vehiculeService.GetAllVehiculesAsync(onlyActive: true);
        model.Employes = IsManager
            ? await _employeeService.GetAllEmployeesAsync()
            : new List<Utilisateur> { await _employeeService.GetEmployeeByIdAsync(GetCurrentUserId()) ?? new Utilisateur() };
    }

    private async Task PopulateEditViewModel(ReservationEditViewModel model)
    {
        model.Vehicules = await _vehiculeService.GetAllVehiculesAsync(onlyActive: true);
        model.Employes = await _employeeService.GetAllEmployeesAsync();
    }
}
