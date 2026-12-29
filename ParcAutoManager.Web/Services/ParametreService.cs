using Microsoft.Data.Sqlite;
using ParcAutoManager.Web.Models;

namespace ParcAutoManager.Web.Services;

/// <summary>
/// Service de gestion des paramètres, sauvegardes et RGPD
/// </summary>
public class ParametreService
{
    private readonly DatabaseService _db;
    private readonly IWebHostEnvironment _environment;

    public ParametreService(DatabaseService db, IWebHostEnvironment environment)
    {
        _db = db;
        _environment = environment;
    }

    // === PARAMÈTRES ===

    public async Task<Dictionary<string, string>> GetAllParametresAsync()
    {
        var resultats = await _db.QueryAsync(
            "SELECT Cle, Valeur FROM parametres",
            reader => new KeyValuePair<string, string>(reader.GetString(0), reader.GetString(1))
        );
        return resultats.ToDictionary(kv => kv.Key, kv => kv.Value);
    }

    public async Task<string?> GetParametreAsync(string cle)
    {
        var result = await _db.QueryFirstOrDefaultAsync(
            "SELECT Valeur FROM parametres WHERE Cle = $cle",
            reader => (string?)reader.GetString(0),
            ("$cle", cle)
        );
        return result;
    }

    public async Task<bool> SetParametreAsync(string cle, string valeur, string? description = null)
    {
        await _db.ExecuteAsync(@"
            INSERT INTO parametres (Cle, Valeur, Description, DateModification)
            VALUES ($cle, $valeur, $description, $date)
            ON CONFLICT(Cle) DO UPDATE SET Valeur = $valeur, DateModification = $date",
            ("$cle", cle),
            ("$valeur", valeur),
            ("$description", (object?)description ?? DBNull.Value),
            ("$date", DateTime.UtcNow.ToString("O"))
        );
        return true;
    }

    // === SAUVEGARDES ===

    public async Task<string> CreateBackupAsync()
    {
        var dataDir = _db.GetDataDirectory();
        var dbPath = Path.Combine(dataDir, "parcauto.db");
        var backupsDir = Path.Combine(dataDir, "backups");
        Directory.CreateDirectory(backupsDir);
        
        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var backupPath = Path.Combine(backupsDir, $"backup_{timestamp}.zip");
        
        // Créer une archive ZIP de la base et des pièces jointes
        if (File.Exists(backupPath))
            File.Delete(backupPath);
        
        System.IO.Compression.ZipFile.CreateFromDirectory(dataDir, backupPath,
            System.IO.Compression.CompressionLevel.Optimal, false);
        
        // Rotation : garder au moins 3 sauvegardes
        var backups = Directory.GetFiles(backupsDir, "backup_*.zip")
            .OrderByDescending(f => f).ToList();
        var nbSauvegardes = int.Parse(await GetParametreAsync("NombreSauvegardes") ?? "3");
        if (backups.Count > nbSauvegardes)
        {
            foreach (var old in backups.Skip(nbSauvegardes))
            {
                File.Delete(old);
            }
        }
        
        return backupPath;
    }

    public async Task<List<string>> GetBackupsAsync()
    {
        var backupsDir = Path.Combine(_db.GetDataDirectory(), "backups");
        if (!Directory.Exists(backupsDir))
            return new List<string>();
        return Directory.GetFiles(backupsDir, "backup_*.zip")
            .OrderByDescending(f => f).ToList();
    }

    public async Task<(bool Success, string? Error)> RestoreBackupAsync(string backupPath)
    {
        if (!File.Exists(backupPath))
            return (false, "Fichier de sauvegarde introuvable.");
        
        // Vérifier que le fichier est dans le dossier des sauvegardes
        var backupsDir = Path.Combine(_db.GetDataDirectory(), "backups");
        var fullBackupPath = Path.GetFullPath(backupPath);
        if (!fullBackupPath.StartsWith(Path.GetFullPath(backupsDir)))
            return (false, "Chemin de sauvegarde non autorisé.");
        
        // Sauvegarde préalable
        await CreateBackupAsync();
        
        // Fermer les connexions et restaurer
        var dataDir = _db.GetDataDirectory();
        var tempDir = Path.Combine(Path.GetTempPath(), $"restore_{Guid.NewGuid()}");
        Directory.CreateDirectory(tempDir);
        
        try
        {
            System.IO.Compression.ZipFile.ExtractToDirectory(backupPath, tempDir);
            
            // Copier les fichiers restaurés
            foreach (var file in Directory.GetFiles(tempDir, "*", SearchOption.AllDirectories))
            {
                var relativePath = Path.GetRelativePath(tempDir, file);
                var targetPath = Path.Combine(dataDir, relativePath);
                Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);
                File.Copy(file, targetPath, true);
            }
            
            return (true, null);
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, true);
        }
    }

    // === RGPD ===

    public async Task<byte[]> ExportEmployeeDataAsync(int employeeId)
    {
        var user = await _db.QueryFirstOrDefaultAsync(
            "SELECT * FROM utilisateurs WHERE Id = $id",
            reader => new Utilisateur
            {
                Id = reader.GetInt32(0), Nom = reader.GetString(1), Prenom = reader.GetString(2),
                Email = reader.GetString(3), Role = reader.GetString(5),
                DateCreation = DateTime.Parse(reader.GetString(11))
            },
            ("$id", employeeId)
        );
        
        if (user == null)
            return Array.Empty<byte>();
        
        var reservations = await _db.QueryAsync(
            "SELECT * FROM reservations WHERE EmployeId = $id",
            reader => new Reservation
            {
                Id = reader.GetInt32(0), VehiculeId = reader.GetInt32(1),
                DateDebut = DateTime.Parse(reader.GetString(3)), DateFin = DateTime.Parse(reader.GetString(4)),
                Motif = reader.GetString(5), Statut = reader.GetString(8)
            },
            ("$id", employeeId)
        );
        
        var incidents = await _db.QueryAsync(
            "SELECT * FROM incidents WHERE DeclareParId = $id",
            reader => new Incident
            {
                Id = reader.GetInt32(0), VehiculeId = reader.GetInt32(1),
                Type = reader.GetString(3), Description = reader.GetString(6),
                DateDeclaration = DateTime.Parse(reader.GetString(7))
            },
            ("$id", employeeId)
        );
        
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"Export RGPD - {user.Prenom} {user.Nom}");
        sb.AppendLine($"Email: {user.Email}");
        sb.AppendLine($"Date d'export: {DateTime.Now:dd/MM/yyyy HH:mm}");
        sb.AppendLine();
        sb.AppendLine("=== RÉSERVATIONS ===");
        foreach (var r in reservations)
        {
            sb.AppendLine($"- Véhicule #{r.VehiculeId} : {r.DateDebut:dd/MM/yyyy} au {r.DateFin:dd/MM/yyyy} [{r.Statut}] - {r.Motif}");
        }
        sb.AppendLine();
        sb.AppendLine("=== INCIDENTS DÉCLARÉS ===");
        foreach (var i in incidents)
        {
            sb.AppendLine($"- {i.Type} le {i.DateDeclaration:dd/MM/yyyy} : {i.Description}");
        }
        
        return System.Text.Encoding.UTF8.GetBytes(sb.ToString());
    }

    public async Task<int> PurgeOldDataAsync(int dureeConservationJours)
    {
        var dateLimite = DateTime.UtcNow.AddDays(-dureeConservationJours).ToString("O");
        
        // Purger les réservations terminées/annulées anciennes
        var nbSupprimees = await _db.ExecuteAsync(@"
            DELETE FROM reservations 
            WHERE Statut IN ('Terminee', 'Annulee', 'Refusee')
            AND DateCreation < $dateLimite",
            ("$dateLimite", dateLimite)
        );
        
        // Purger le journal ancien
        await _db.ExecuteAsync(
            "DELETE FROM journal_operations WHERE DateOperation < $dateLimite",
            ("$dateLimite", dateLimite)
        );
        
        return nbSupprimees;
    }
}
