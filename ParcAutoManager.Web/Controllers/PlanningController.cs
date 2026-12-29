using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParcAutoManager.Web.Models;
using ParcAutoManager.Web.Services;

namespace ParcAutoManager.Web.Controllers;

[Authorize]
public class PlanningController : Controller
{
    private readonly PlanningService _planningService;

    public PlanningController(PlanningService planningService)
    {
        _planningService = planningService;
    }

    // GET: /Planning?vue=Mois&date=2025-01-15&vehiculeId=1&employeId=2
    public async Task<IActionResult> Index(
        string vue = "Mois",
        DateTime? date = null,
        int? vehiculeId = null,
        int? employeId = null)
    {
        var dateRef = date ?? DateTime.Today;
        var model = await _planningService.GetPlanningAsync(vue, dateRef, vehiculeId, employeId);
        return View(model);
    }

    // GET: /Planning/Annuel?annee=2025&vehiculeId=1
    public async Task<IActionResult> Annuel(int? annee = null, int? vehiculeId = null)
    {
        var model = await _planningService.GetPlanningAnnuelAsync(annee ?? DateTime.Now.Year, vehiculeId);
        return View(model);
    }
}
