using Microsoft.Data.Sqlite;
using ParcAutoManager.Web.Models;

namespace ParcAutoManager.Web.Services;

/// <summary>
/// Service de gestion des entretiens et incidents
/// </summary>
public class EntretienIncidentService
{
    private readonly DatabaseService _db;

    public EntretienIncidentService(DatabaseService db)
    {
        _db = db;
    }

    // === ENTRETIENS ===

    public async Task<List<Entretien>> GetAllEntretiensAsync()
    {
        return await _db.QueryAsync(
            "SELECT * FROM entretiens ORDER BY Date DESC",
            MapEntretien
        );
    }

    public async Task<Entretien?> CreateEntretienAsync(EntretienCreateViewModel model)
    {
        var id = await _db.ExecuteAsync(@"
            INSERT INTO entretiens (VehiculeId, Nature, Date, Kilometrage, Cout, Garage, ProchaineEcheance, ImmobiliseVehicule, DateCreation)
            VALUES ($vehId, $nature, $date, $km, $cout, $garage, $echeance, $immobilise, $dateCreation);
            SELECT last_insert_rowid();",
            ("$vehId", model.VehiculeId),
            ("$nature", model.Nature),
            ("$date", model.Date.ToString("O")),
            ("$km", model.Kilometrage),
            ("$cout", model.Cout),
            ("$garage", (object?)model.Garage ?? DBNull.Value),
            ("$echeance", model.ProchaineEcheance?.ToString("O") ?? (object?)DBNull.Value),
            ("$immobilise", model.ImmobiliseVehicule ? 1 : 0),
            ("$dateCreation", DateTime.UtcNow.ToString("O"))
        );

        // Si immobilisation, mettre le véhicule en maintenance
        if (model.ImmobiliseVehicule)
        {
            await _db.ExecuteAsync(
                "UPDATE vehicules SET EnMaintenance = 1 WHERE Id = $id",
                ("$id", model.VehiculeId)
            );
        }

        return await _db.QueryFirstOrDefaultAsync(
            "SELECT * FROM entretiens WHERE Id = $id",
            MapEntretien,
            ("$id", (int)id)
        );
    }

    public async Task<List<alerteEcheance>> GetAlertesAsync()
    {
        var alertes = new List<alerteEcheance>();
        var vehicules = await _db.QueryAsync(
            "SELECT * FROM vehicules WHERE Actif = 1", MapVehicule);
        
        foreach (var v in vehicules)
        {
            // Dernier entretien pour calculer la prochaine échéance
            var dernierEntretien = await _db.QueryFirstOrDefaultAsync(
                "SELECT * FROM entretiens WHERE VehiculeId = $id ORDER BY Date DESC LIMIT 1",
                MapEntretien,
                ("$id", v.Id)
            );
            
            if (dernierEntretien?.ProchaineEcheance.HasValue == true)
            {
                var jours = (dernierEntretien.ProchaineEcheance.Value - DateTime.Today).Days;
                if (jours <= 30)
                {
                    alertes.Add(new alerteEcheance
                    {
                        VehiculeId = v.Id,
                        Vehicule = $"{v.Immatriculation} - {v.Marque} {v.Modele}",
                        TypeEcheance = $"Entretien ({dernierEntretien.Nature})",
                        Echeance = dernierEntretien.ProchaineEcheance.Value,
                        JoursRestants = jours
                    });
                }
            }
        }
        
        return alertes.OrderBy(a => a.JoursRestants).ToList();
    }

    // === INCIDENTS ===

    public async Task<List<Incident>> GetAllIncidentsAsync()
    {
        return await _db.QueryAsync(
            "SELECT * FROM incidents ORDER BY DateDeclaration DESC",
            MapIncident
        );
    }

    public async Task<List<Incident>> GetIncidentsByVehiculeAsync(int vehiculeId)
    {
        return await _db.QueryAsync(
            "SELECT * FROM incidents WHERE VehiculeId = $id ORDER BY DateDeclaration DESC",
            MapIncident,
            ("$id", vehiculeId)
        );
    }

    public async Task<Incident?> GetIncidentByIdAsync(int id)
    {
        return await _db.QueryFirstOrDefaultAsync(
            "SELECT * FROM incidents WHERE Id = $id",
            MapIncident,
            ("$id", id)
        );
    }

    public async Task<Incident?> CreateIncidentAsync(IncidentCreateViewModel model, int declareParId)
    {
        var id = await _db.ExecuteAsync(@"
            INSERT INTO incidents (VehiculeId, DeclareParId, Type, Priorite, Statut, Description, DateDeclaration)
            VALUES ($vehId, $declarePar, $type, $priorite, 'Nouveau', $description, $date);
            SELECT last_insert_rowid();",
            ("$vehId", model.VehiculeId),
            ("$declarePar", declareParId),
            ("$type", model.Type),
            ("$priorite", model.Priorite),
            ("$description", model.Description),
            ("$date", DateTime.UtcNow.ToString("O"))
        );

        return await GetIncidentByIdAsync((int)id);
    }

    public async Task<bool> UpdateIncidentAsync(IncidentEditViewModel model, int resolvedById)
    {
        var dateResolution = model.Statut == "Resolu" ? DateTime.UtcNow.ToString("O") : (string?)null;
        var resoluPar = model.Statut == "Resolu" ? resolvedById : (int?)null;
        
        await _db.ExecuteAsync(@"
            UPDATE incidents SET Priorite = $priorite, Statut = $statut, Description = $description,
                DateResolution = $dateRes, ResoluParId = $resoluPar
            WHERE Id = $id",
            ("$priorite", model.Priorite),
            ("$statut", model.Statut),
            ("$description", model.Description),
            ("$dateRes", (object?)dateResolution ?? DBNull.Value),
            ("$resoluPar", (object?)resoluPar ?? DBNull.Value),
            ("$id", model.Id)
        );
        return true;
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
}
