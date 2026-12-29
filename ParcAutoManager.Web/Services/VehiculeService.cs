using Microsoft.Data.Sqlite;
using ParcAutoManager.Web.Models;

namespace ParcAutoManager.Web.Services;

/// <summary>
/// Service de gestion des véhicules
/// </summary>
public class VehiculeService
{
    private readonly DatabaseService _db;
    private readonly IWebHostEnvironment _environment;
    private const long MaxFileSize = 5 * 1024 * 1024; // 5 Mo
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
    private static readonly string[] AllowedMimeTypes = { "image/jpeg", "image/png", "image/webp" };

    public VehiculeService(DatabaseService db, IWebHostEnvironment environment)
    {
        _db = db;
        _environment = environment;
    }

    public async Task<List<Vehicule>> GetAllVehiculesAsync(bool onlyActive = false)
    {
        var sql = onlyActive
            ? "SELECT * FROM vehicules WHERE Actif = 1 AND EnMaintenance = 0 ORDER BY Marque, Modele"
            : "SELECT * FROM vehicules ORDER BY Marque, Modele";
        return await _db.QueryAsync(sql, MapVehicule);
    }

    public async Task<Vehicule?> GetVehiculeByIdAsync(int id)
    {
        return await _db.QueryFirstOrDefaultAsync(
            "SELECT * FROM vehicules WHERE Id = $id",
            MapVehicule,
            ("$id", id)
        );
    }

    public async Task<Vehicule?> GetVehiculeByImmatriculationAsync(string immatriculation)
    {
        return await _db.QueryFirstOrDefaultAsync(
            "SELECT * FROM vehicules WHERE Immatriculation = $immat",
            MapVehicule,
            ("$immat", immatriculation)
        );
    }

    public async Task<(Vehicule? Vehicule, string? Error)> CreateVehiculeAsync(
        VehiculeCreateViewModel model, string photoPath)
    {
        // Vérifier l'unicité de l'immatriculation
        var existing = await GetVehiculeByImmatriculationAsync(model.Immatriculation);
        if (existing != null)
            return (null, "Ce véhicule avec cette immatriculation existe déjà.");

        var vehiculeId = await _db.ExecuteAsync(@"
            INSERT INTO vehicules (Immatriculation, Marque, Modele, Annee, Couleur, KilometrageActuel, Actif, EnMaintenance, PhotoPath, DateCreation)
            VALUES ($immat, $marque, $modele, $annee, $couleur, $km, $actif, $maintenance, $photo, $date);
            SELECT last_insert_rowid();",
            ("$immat", model.Immatriculation.ToUpper()),
            ("$marque", model.Marque),
            ("$modele", model.Modele),
            ("$annee", model.Annee),
            ("$couleur", model.Couleur),
            ("$km", model.KilometrageActuel),
            ("$actif", model.Actif ? 1 : 0),
            ("$maintenance", model.EnMaintenance ? 1 : 0),
            ("$photo", photoPath),
            ("$date", DateTime.UtcNow.ToString("O"))
        );

        var vehicule = await GetVehiculeByIdAsync((int)vehiculeId);
        return (vehicule, null);
    }

    public async Task<(bool Success, string? Error)> UpdateVehiculeAsync(VehiculeEditViewModel model, string? newPhotoPath)
    {
        // Vérifier l'unicité de l'immatriculation (sauf pour ce véhicule)
        var existing = await GetVehiculeByImmatriculationAsync(model.Immatriculation);
        if (existing != null && existing.Id != model.Id)
            return (false, "Cette immatriculation est déjà utilisée par un autre véhicule.");

        var photoPath = newPhotoPath ?? model.PhotoPath;

        await _db.ExecuteAsync(@"
            UPDATE vehicules
            SET Immatriculation = $immat, Marque = $marque, Modele = $modele, Annee = $annee,
                Couleur = $couleur, KilometrageActuel = $km, Actif = $actif,
                EnMaintenance = $maintenance, PhotoPath = $photo
            WHERE Id = $id",
            ("$immat", model.Immatriculation.ToUpper()),
            ("$marque", model.Marque),
            ("$modele", model.Modele),
            ("$annee", model.Annee),
            ("$couleur", model.Couleur),
            ("$km", model.KilometrageActuel),
            ("$actif", model.Actif ? 1 : 0),
            ("$maintenance", model.EnMaintenance ? 1 : 0),
            ("$photo", photoPath),
            ("$id", model.Id)
        );

        return (true, null);
    }

    public async Task<bool> ToggleActiveAsync(int id)
    {
        // Vérifier s'il y a un historique (réservations)
        var hasHistory = await _db.QueryFirstOrDefaultAsync(
            "SELECT COUNT(*) FROM reservations WHERE VehiculeId = $id",
            reader => reader.GetInt32(0),
            ("$id", id)
        );

        var vehicule = await GetVehiculeByIdAsync(id);
        if (vehicule == null) return false;

        if (vehicule.Actif && hasHistory > 0)
        {
            // Désactivation au lieu de suppression si historique
            await _db.ExecuteAsync(@"
                UPDATE vehicules SET Actif = 0, DateDesactivation = $date WHERE Id = $id",
                ("$date", DateTime.UtcNow.ToString("O")),
                ("$id", id)
            );
        }
        else
        {
            await _db.ExecuteAsync(
                "UPDATE vehicules SET Actif = $actif, DateDesactivation = $date WHERE Id = $id",
                ("$actif", vehicule.Actif ? 0 : 1),
                ("$date", vehicule.Actif ? DateTime.UtcNow.ToString("O") : null),
                ("$id", id)
            );
        }
        return true;
    }

    public async Task<bool> SetMaintenanceAsync(int id, bool enMaintenance)
    {
        await _db.ExecuteAsync(
            "UPDATE vehicules SET EnMaintenance = $maintenance WHERE Id = $id",
            ("$maintenance", enMaintenance ? 1 : 0),
            ("$id", id)
        );
        return true;
    }

    public async Task UpdateKilometrageAsync(int vehiculeId, int nouveauKilometrage)
    {
        await _db.ExecuteAsync(
            "UPDATE vehicules SET KilometrageActuel = $km WHERE Id = $id",
            ("$km", nouveauKilometrage),
            ("$id", vehiculeId)
        );
    }

    public async Task<List<Reservation>> GetVehiculeReservationsAsync(int vehiculeId)
    {
        return await _db.QueryAsync(
            "SELECT * FROM reservations WHERE VehiculeId = $id ORDER BY DateDebut DESC",
            MapReservation,
            ("$id", vehiculeId)
        );
    }

    public async Task<List<Entretien>> GetVehiculeEntretiensAsync(int vehiculeId)
    {
        return await _db.QueryAsync(
            "SELECT * FROM entretiens WHERE VehiculeId = $id ORDER BY Date DESC",
            MapEntretien,
            ("$id", vehiculeId)
        );
    }

    public async Task<List<Incident>> GetVehiculeIncidentsAsync(int vehiculeId)
    {
        return await _db.QueryAsync(
            "SELECT * FROM incidents WHERE VehiculeId = $id ORDER BY DateDeclaration DESC",
            MapIncident,
            ("$id", vehiculeId)
        );
    }

    /// <summary>
    /// Sauvegarde une photo de véhicule en vérifiant le contenu du fichier
    /// </summary>
    public async Task<string?> SavePhotoAsync(IFormFile? photo)
    {
        if (photo == null || photo.Length == 0)
            return null;

        if (photo.Length > MaxFileSize)
            throw new InvalidOperationException("Le fichier est trop volumineux (max 5 Mo).");

        var extension = Path.GetExtension(photo.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
            throw new InvalidOperationException("Type de fichier non autorisé.");

        // Vérifier le type MIME
        if (!AllowedMimeTypes.Contains(photo.ContentType))
            throw new InvalidOperationException("Type de contenu non autorisé.");

        // Vérifier les magic bytes (signature du fichier)
        using var stream = photo.OpenReadStream();
        var header = new byte[12];
        var bytesRead = await stream.ReadAsync(header);
        if (bytesRead < 4 || !IsValidImageHeader(header, extension))
            throw new InvalidOperationException("Le contenu du fichier ne correspond pas à son extension.");

        // Sauvegarder hors du site
        var dataDir = _db.GetDataDirectory();
        var photosDir = Path.Combine(dataDir, "photos");
        Directory.CreateDirectory(photosDir);

        var fileName = $"{Guid.NewGuid()}{extension}";
        var filePath = Path.Combine(photosDir, fileName);

        using (var fileStream = new FileStream(filePath, FileMode.Create))
        {
            await photo.CopyToAsync(fileStream);
        }

        return filePath;
    }

    private static bool IsValidImageHeader(byte[] header, string extension)
    {
        return extension switch
        {
            ".jpg" or ".jpeg" => header[0] == 0xFF && header[1] == 0xD8,
            ".png" => header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47,
            ".webp" => header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46,
            _ => false
        };
    }

    private Vehicule MapVehicule(SqliteDataReader reader)
    {
        return new Vehicule
        {
            Id = reader.GetInt32(0),
            Immatriculation = reader.GetString(1),
            Marque = reader.GetString(2),
            Modele = reader.GetString(3),
            Annee = reader.GetInt32(4),
            Couleur = reader.GetString(5),
            KilometrageActuel = reader.GetInt32(6),
            Actif = reader.GetInt32(7) == 1,
            EnMaintenance = reader.GetInt32(8) == 1,
            PhotoPath = reader.IsDBNull(9) ? null : reader.GetString(9),
            DateCreation = DateTime.Parse(reader.GetString(10)),
            DateDesactivation = reader.IsDBNull(11) ? null : DateTime.Parse(reader.GetString(11))
        };
    }

    private Reservation MapReservation(SqliteDataReader reader)
    {
        return new Reservation
        {
            Id = reader.GetInt32(0),
            VehiculeId = reader.GetInt32(1),
            EmployeId = reader.GetInt32(2),
            DateDebut = DateTime.Parse(reader.GetString(3)),
            DateFin = DateTime.Parse(reader.GetString(4)),
            Motif = reader.GetString(5),
            Destination = reader.IsDBNull(6) ? null : reader.GetString(6),
            Commentaire = reader.IsDBNull(7) ? null : reader.GetString(7),
            Statut = reader.GetString(8),
            DateCreation = DateTime.Parse(reader.GetString(9)),
            CreeParId = reader.IsDBNull(10) ? null : reader.GetInt32(10),
            DateValidation = reader.IsDBNull(11) ? null : DateTime.Parse(reader.GetString(11)),
            ValideParId = reader.IsDBNull(12) ? null : reader.GetInt32(12)
        };
    }

    private Entretien MapEntretien(SqliteDataReader reader)
    {
        return new Entretien
        {
            Id = reader.GetInt32(0),
            VehiculeId = reader.GetInt32(1),
            Nature = reader.GetString(2),
            Date = DateTime.Parse(reader.GetString(3)),
            Kilometrage = reader.GetInt32(4),
            Cout = reader.GetDecimal(5),
            Garage = reader.IsDBNull(6) ? null : reader.GetString(6),
            ProchaineEcheance = reader.IsDBNull(7) ? null : DateTime.Parse(reader.GetString(7)),
            ImmobiliseVehicule = reader.GetInt32(8) == 1,
            FacturePath = reader.IsDBNull(9) ? null : reader.GetString(9),
            DateCreation = DateTime.Parse(reader.GetString(10))
        };
    }

    private Incident MapIncident(SqliteDataReader reader)
    {
        return new Incident
        {
            Id = reader.GetInt32(0),
            VehiculeId = reader.GetInt32(1),
            DeclareParId = reader.GetInt32(2),
            Type = reader.GetString(3),
            Priorite = reader.GetString(4),
            Statut = reader.GetString(5),
            Description = reader.GetString(6),
            DateDeclaration = DateTime.Parse(reader.GetString(7)),
            DateResolution = reader.IsDBNull(8) ? null : DateTime.Parse(reader.GetString(8)),
            ResoluParId = reader.IsDBNull(9) ? null : reader.GetInt32(9)
        };
    }
}
