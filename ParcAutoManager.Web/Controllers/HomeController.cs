using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParcAutoManager.Web.Models;
using ParcAutoManager.Web.Services;
using System.Diagnostics;

namespace ParcAutoManager.Web.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly StatistiquesService _statsService;
    private readonly DatabaseService _db;
    private readonly ILogger<HomeController> _logger;

    public HomeController(StatistiquesService statsService, DatabaseService db, ILogger<HomeController> logger)
    {
        _statsService = statsService;
        _db = db;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        var model = await _statsService.GetTableauDeBordAsync();
        return View(model);
    }

    [Authorize(Policy = "Responsable")]
    public async Task<IActionResult> Historique(
        DateTime? dateDebut, DateTime? dateFin, int? vehiculeId, int? employeId)
    {
        var items = await _statsService.GetHistoriqueAsync(dateDebut, dateFin, vehiculeId, employeId, null);
        return View(items);
    }

    [Authorize(Policy = "Responsable")]
    public async Task<IActionResult> Statistiques(int? annee = null)
    {
        var anneeRef = annee ?? DateTime.Now.Year;
        var stats = await _statsService.GetStatistiquesAvanceesAsync(anneeRef);
        ViewData["Annee"] = anneeRef;
        return View(stats);
    }

    [Authorize(Policy = "Responsable")]
    public async Task<IActionResult> ExportCsv(string type = "reservations")
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Type;ID;Date;Véhicule;Employé;Statut;Détails");
        
        var items = await _statsService.GetHistoriqueAsync(null, null, null, null, type);
        foreach (var item in items)
        {
            sb.AppendLine($"{item.Type};{item.Id};{item.Date:dd/MM/yyyy HH:mm};{item.Vehicule};{item.Employe};{item.Statut};{item.Details.Replace(";", ",")}");
        }
        
        var bytes = System.Text.Encoding.UTF8.GetBytes(sb.ToString());
        return File(bytes, "text/csv", $"export_{type}_{DateTime.Now:yyyyMMdd}.csv");
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
