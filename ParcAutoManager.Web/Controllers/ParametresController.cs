using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParcAutoManager.Web.Services;

namespace ParcAutoManager.Web.Controllers;

[Authorize(Policy = "Administrateur")]
public class ParametresController : Controller
{
    private readonly ParametreService _parametreService;
    private readonly ILogger<ParametresController> _logger;

    public ParametresController(ParametreService parametreService, ILogger<ParametresController> logger)
    {
        _parametreService = parametreService;
        _logger = logger;
    }

    // GET: /Parametres
    public async Task<IActionResult> Index()
    {
        var parametres = await _parametreService.GetAllParametresAsync();
        var backups = await _parametreService.GetBackupsAsync();
        ViewData["Backups"] = backups;
        return View(parametres);
    }

    // POST: /Parametres/Save
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(Dictionary<string, string> parametres)
    {
        foreach (var kv in parametres)
        {
            await _parametreService.SetParametreAsync(kv.Key, kv.Value);
        }
        TempData["SuccessMessage"] = "Paramètres enregistrés.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Parametres/Backup
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateBackup()
    {
        try
        {
            var path = await _parametreService.CreateBackupAsync();
            TempData["SuccessMessage"] = $"Sauvegarde créée : {Path.GetFileName(path)}";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la sauvegarde");
            TempData["ErrorMessage"] = "Erreur lors de la sauvegarde.";
        }
        return RedirectToAction(nameof(Index));
    }

    // POST: /Parametres/Restore
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restore(string backupPath)
    {
        try
        {
            var (success, error) = await _parametreService.RestoreBackupAsync(backupPath);
            if (success)
            {
                TempData["SuccessMessage"] = "Restauration effectuée avec succès.";
            }
            else
            {
                TempData["ErrorMessage"] = error;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la restauration");
            TempData["ErrorMessage"] = "Erreur lors de la restauration.";
        }
        return RedirectToAction(nameof(Index));
    }

    // GET: /Parametres/ExportEmployee/5
    public async Task<IActionResult> ExportEmployee(int id)
    {
        var data = await _parametreService.ExportEmployeeDataAsync(id);
        if (data.Length == 0)
        {
            return NotFound();
        }
        return File(data, "text/plain", $"export_rgpd_employe_{id}.txt");
    }

    // POST: /Parametres/Purge
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Purge(int dureeJours)
    {
        var nb = await _parametreService.PurgeOldDataAsync(dureeJours);
        TempData["SuccessMessage"] = $"Purge effectuée : {nb} enregistrement(s) supprimé(s).";
        return RedirectToAction(nameof(Index));
    }
}
