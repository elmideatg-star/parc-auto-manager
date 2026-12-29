using Microsoft.Data.Sqlite;
using ParcAutoManager.Web.Models;

namespace ParcAutoManager.Web.Services;

/// <summary>
/// Service de statistiques et tableau de bord
/// </summary>
public class StatistiquesService
{
    private readonly DatabaseService _db;

    public StatistiquesService(DatabaseService db)
    {
        _db = db;
    }

    public async Task<TableauDeBordViewModel> GetTableauDeBordAsync()
    {
        var model = new TableauDeBordViewModel();
        
        // Compteurs
        model.NbVehiculesActifs = await GetCountAsync("SELECT COUNT(*) FROM vehicules WHERE Actif = 1");
        model.NbVehiculesMaintenance = await GetCountAsync("SELECT COUNT(*) FROM vehicules WHERE EnMaintenance = 1");
        model.NbEmployesActifs = await GetCountAsync("SELECT COUNT(*) FROM utilisateurs WHERE Actif = 1");
        model.NbReservationsEnAttente = await GetCountAsync("SELECT COUNT(*) FROM reservations WHERE Statut = 'EnAttente'");
        model.NbReservationsValidees = await GetCountAsync("SELECT COUNT(*) FROM reservations WHERE Statut = 'Validee'");
        model.NbIncidentsOuverts = await GetCountAsync("SELECT COUNT(*) FROM incidents WHERE Statut IN ('Nouveau', 'EnCours')");
        
        // Réservations du mois en cours
        var debutMois = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1).ToString("O");
        model.NbReservationsMois = await GetCountAsync(
            "SELECT COUNT(*) FROM reservations WHERE DateDebut >= $debut", ("$debut", debutMois));
        
        // Véhicules les plus réservés (top 5)
        model.TopVehicules = await _db.QueryAsync(
            @"SELECT v.Immatriculation || ' - ' || v.Marque || ' ' || v.Modele as Nom, COUNT(*) as Nb
              FROM reservations r JOIN vehicules v ON r.VehiculeId = v.Id
              WHERE r.Statut IN ('Validee', 'Terminee')
              GROUP BY v.Id ORDER BY Nb DESC LIMIT 5",
            reader => new StatItem { Label = reader.GetString(0), Valeur = reader.GetInt32(1) }
        );
        
        // Réservations par statut (pour graphique)
        model.ReservationsParStatut = await _db.QueryAsync(
            @"SELECT Statut, COUNT(*) FROM reservations GROUP BY Statut",
            reader => new StatItem { Label = reader.GetString(0), Valeur = reader.GetInt32(1) }
        );
        
        // Incidents par priorité
        model.IncidentsParPriorite = await _db.QueryAsync(
            @"SELECT Priorite, COUNT(*) FROM incidents WHERE Statut != 'Resolu' GROUP BY Priorite",
            reader => new StatItem { Label = reader.GetString(0), Valeur = reader.GetInt32(1) }
        );
        
        // Réservations récentes
        model.ReservationsRecentes = await _db.QueryAsync(
            @"SELECT r.Id, v.Immatriculation, u.Prenom || ' ' || u.Nom, r.DateDebut, r.Statut
              FROM reservations r
              JOIN vehicules v ON r.VehiculeId = v.Id
              JOIN utilisateurs u ON r.EmployeId = u.Id
              ORDER BY r.DateCreation DESC LIMIT 10",
            reader => new ReservationResume
            {
                Id = reader.GetInt32(0),
                Vehicule = reader.GetString(1),
                Employe = reader.GetString(2),
                DateDebut = DateTime.Parse(reader.GetString(3)),
                Statut = reader.GetString(4)
            }
        );
        
        // Alertes échéances
        model.NbAlertesEcheances = await GetCountAsync(
            "SELECT COUNT(*) FROM entretiens WHERE ProchaineEcheance IS NOT NULL AND ProchaineEcheance <= date('now', '+30 days')");
        
        return model;
    }

    public async Task<List<HistoriqueItem>> GetHistoriqueAsync(
        DateTime? dateDebut, DateTime? dateFin, int? vehiculeId, int? employeId, string? type)
    {
        var sql = @"SELECT 'Reservation' as Type, r.Id, r.DateCreation as Date,
                           v.Immatriculation, u.Prenom || ' ' || u.Nom as Employe, r.Statut, r.Motif
                    FROM reservations r
                    JOIN vehicules v ON r.VehiculeId = v.Id
                    JOIN utilisateurs u ON r.EmployeId = u.Id
                    WHERE 1=1";
        var parameters = new List<(string, object?)>();
        
        if (dateDebut.HasValue)
        {
            sql += " AND r.DateCreation >= $debut";
            parameters.Add(("$debut", dateDebut.Value.ToString("O")));
        }
        if (dateFin.HasValue)
        {
            sql += " AND r.DateCreation <= $fin";
            parameters.Add(("$fin", dateFin.Value.ToString("O")));
        }
        if (vehiculeId.HasValue)
        {
            sql += " AND r.VehiculeId = $vehId";
            parameters.Add(("$vehId", vehiculeId.Value));
        }
        if (employeId.HasValue)
        {
            sql += " AND r. EmployeId = $empId";
            parameters.Add(("$empId", employeId.Value));
        }
        sql += " ORDER BY r.DateCreation DESC LIMIT 500";
        
        return await _db.QueryAsync(sql, reader => new HistoriqueItem
        {
            Type = reader.GetString(0),
            Id = reader.GetInt32(1),
            Date = DateTime.Parse(reader.GetString(2)),
            Vehicule = reader.GetString(3),
            Employe = reader.GetString(4),
            Statut = reader.GetString(5),
            Details = reader.GetString(6)
        }, parameters.ToArray());
    }

    public async Task<Dictionary<string, object>> GetStatistiquesAvanceesAsync(int annee)
    {
        var stats = new Dictionary<string, object>();
        var debutAnnee = new DateTime(annee, 1, 1).ToString("O");
        var finAnnee = new DateTime(annee, 12, 31, 23, 59, 59).ToString("O");
        
        // Réservations par mois
        var reservationsParMois = await _db.QueryAsync(
            @"SELECT CAST(strftime('%m', DateDebut) AS INTEGER) as Mois, COUNT(*) as Nb
              FROM reservations 
              WHERE DateDebut >= $debut AND DateDebut <= $fin AND Statut IN ('Validee', 'Terminee')
              GROUP BY Mois ORDER BY Mois",
            reader => new StatItem { Label = reader.GetInt32(0).ToString(), Valeur = reader.GetInt32(1) },
            ("$debut", debutAnnee),
            ("$fin", finAnnee)
        );
        stats["ReservationsParMois"] = reservationsParMois;
        
        // Coût total des entretiens
        var coutEntretiens = await _db.QueryFirstOrDefaultAsync(
            @"SELECT COALESCE(SUM(Cout), 0) FROM entretiens 
              WHERE Date >= $debut AND Date <= $fin",
            reader => (decimal?)reader.GetDecimal(0),
            ("$debut", debutAnnee),
            ("$fin", finAnnee)
        );
        stats["CoutEntretiens"] = coutEntretiens ?? 0m;
        
        // Distance totale parcourue
        stats["DistanceTotale"] = 0; // À calculer à partir des départs/retours
        
        // Taux d'utilisation par véhicule
        var utilisationVehicules = await _db.QueryAsync(
            @"SELECT v.Immatriculation || ' - ' || v.Marque || ' ' || v.Modele,
                     COUNT(DISTINCT date(r.DateDebut)) * 1.0 / 365 * 100 as Taux
              FROM vehicules v
              LEFT JOIN reservations r ON v.Id = r.VehiculeId AND r.Statut IN ('Validee', 'Terminee')
                AND r.DateDebut >= $debut AND r.DateDebut <= $fin
              WHERE v.Actif = 1
              GROUP BY v.Id ORDER BY Taux DESC",
            reader => new StatItem
            {
                Label = reader.GetString(0),
                Valeur = (int)Math.Round(reader.IsDBNull(1) ? 0 : reader.GetDouble(1))
            },
            ("$debut", debutAnnee),
            ("$fin", finAnnee)
        );
        stats["UtilisationVehicules"] = utilisationVehicules;
        
        return stats;
    }

    private async Task<int> GetCountAsync(string sql, params (string, object?)[] parameters)
    {
        var result = await _db.QueryFirstOrDefaultAsync(
            sql, reader => (int?)reader.GetInt32(0), parameters);
        return result ?? 0;
    }
}

public class TableauDeBordViewModel
{
    public int NbVehiculesActifs { get; set; }
    public int NbVehiculesMaintenance { get; set; }
    public int NbEmployesActifs { get; set; }
    public int NbReservationsEnAttente { get; set; }
    public int NbReservationsValidees { get; set; }
    public int NbReservationsMois { get; set; }
    public int NbIncidentsOuverts { get; set; }
    public int NbAlertesEcheances { get; set; }
    public List<StatItem> TopVehicules { get; set; } = new();
    public List<StatItem> ReservationsParStatut { get; set; } = new();
    public List<StatItem> IncidentsParPriorite { get; set; } = new();
    public List<ReservationResume> ReservationsRecentes { get; set; } = new();
}

public class StatItem
{
    public string Label { get; set; } = string.Empty;
    public int Valeur { get; set; }
}

public class ReservationResume
{
    public int Id { get; set; }
    public string Vehicule { get; set; } = string.Empty;
    public string Employe { get; set; } = string.Empty;
    public DateTime DateDebut { get; set; }
    public string Statut { get; set; } = string.Empty;
}

public class HistoriqueItem
{
    public string Type { get; set; } = string.Empty;
    public int Id { get; set; }
    public DateTime Date { get; set; }
    public string Vehicule { get; set; } = string.Empty;
    public string Employe { get; set; } = string.Empty;
    public string Statut { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
}
