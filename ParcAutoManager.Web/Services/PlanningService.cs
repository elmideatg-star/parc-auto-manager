using Microsoft.Data.Sqlite;
using ParcAutoManager.Web.Models;

namespace ParcAutoManager.Web.Services;

/// <summary>
/// Service de planning
/// </summary>
public class PlanningService
{
    private readonly DatabaseService _db;

    public PlanningService(DatabaseService db)
    {
        _db = db;
    }

    public async Task<PlanningViewModel> GetPlanningAsync(
        string vue, DateTime dateReference, int? vehiculeId, int? employeId)
    {
        var (debut, fin) = GetPeriode(vue, dateReference);
        
        var sql = @"SELECT r.Id, v.Immatriculation || ' - ' || v.Marque || ' ' || v.Modele,
                           u.Prenom || ' ' || u.Nom, r.DateDebut, r.DateFin, r.Statut, r.Motif
                    FROM reservations r
                    JOIN vehicules v ON r.VehiculeId = v.Id
                    JOIN utilisateurs u ON r.EmployeId = u.Id
                    WHERE r.DateDebut < $fin AND r.DateFin > $debut
                      AND r.Statut IN ('EnAttente', 'Validee', 'Terminee')";
        var parameters = new List<(string, object?)>
        {
            ("$debut", debut.ToString("O")),
            ("$fin", fin.ToString("O"))
        };
        
        if (vehiculeId.HasValue)
        {
            sql += " AND r.VehiculeId = $vehId";
            parameters.Add(("$vehId", vehiculeId.Value));
        }
        if (employeId.HasValue)
        {
            sql += " AND r.EmployeId = $empId";
            parameters.Add(("$empId", employeId.Value));
        }
        sql += " ORDER BY r.DateDebut";

        var items = await _db.QueryAsync(sql, reader => new PlanningItem
        {
            ReservationId = reader.GetInt32(0),
            Vehicule = reader.GetString(1),
            Employe = reader.GetString(2),
            DateDebut = DateTime.Parse(reader.GetString(3)),
            DateFin = DateTime.Parse(reader.GetString(4)),
            Statut = reader.GetString(5),
            Motif = reader.GetString(6)
        }, parameters.ToArray());

        // Grouper par jour
        var itemsParJour = new Dictionary<string, List<PlanningItem>>();
        foreach (var item in items)
        {
            var d = item.DateDebut.Date;
            while (d <= item.DateFin.Date)
            {
                var key = d.ToString("yyyy-MM-dd");
                if (!itemsParJour.ContainsKey(key))
                    itemsParJour[key] = new List<PlanningItem>();
                itemsParJour[key].Add(item);
                d = d.AddDays(1);
            }
        }

        // Charger les listes pour les filtres
        var vehicules = await _db.QueryAsync(
            "SELECT * FROM vehicules WHERE Actif = 1 ORDER BY Marque, Modele", MapVehicule);
        var employes = await _db.QueryAsync(
            "SELECT * FROM utilisateurs WHERE Actif = 1 ORDER BY Nom, Prenom", MapUtilisateur);

        return new PlanningViewModel
        {
            Vue = vue,
            DateReference = dateReference,
            VehiculeId = vehiculeId,
            EmployeId = employeId,
            Vehicules = vehicules,
            Employes = employes,
            Items = items,
            ItemsParJour = itemsParJour
        };
    }

    public async Task<PlanningAnnuelViewModel> GetPlanningAnnuelAsync(int annee, int? vehiculeId)
    {
        var debut = new DateTime(annee, 1, 1);
        var fin = new DateTime(annee, 12, 31, 23, 59, 59);

        var sql = @"SELECT r.Id, v.Id as VehId, v.Immatriculation || ' - ' || v.Marque || ' ' || v.Modele,
                           u.Prenom || ' ' || u.Nom, r.DateDebut, r.DateFin, r.Statut, r.Motif
                    FROM reservations r
                    JOIN vehicules v ON r.VehiculeId = v.Id
                    JOIN utilisateurs u ON r.EmployeId = u.Id
                    WHERE r.DateDebut <= $fin AND r.DateFin >= $debut
                      AND r.Statut IN ('EnAttente', 'Validee', 'Terminee')";
        var parameters = new List<(string, object?)>
        {
            ("$debut", debut.ToString("O")),
            ("$fin", fin.ToString("O"))
        };
        if (vehiculeId.HasValue)
        {
            sql += " AND r.VehiculeId = $vehId";
            parameters.Add(("$vehId", vehiculeId.Value));
        }

        var reservations = await _db.QueryAsync(sql, reader => new
        {
            ReservationId = reader.GetInt32(0),
            VehId = reader.GetInt32(1),
            Vehicule = reader.GetString(2),
            Employe = reader.GetString(3),
            DateDebut = DateTime.Parse(reader.GetString(4)),
            DateFin = DateTime.Parse(reader.GetString(5)),
            Statut = reader.GetString(6),
            Motif = reader.GetString(7)
        }, parameters.ToArray());

        // Compter les réservations par mois/jour
        var parMoisJour = new Dictionary<int, Dictionary<int, int>>();
        var joursParVehicule = new Dictionary<int, int>();
        
        foreach (var r in reservations)
        {
            var d = r.DateDebut.Date;
            while (d <= r.DateFin.Date && d.Year == annee)
            {
                if (!parMoisJour.ContainsKey(d.Month))
                    parMoisJour[d.Month] = new Dictionary<int, int>();
                if (!parMoisJour[d.Month].ContainsKey(d.Day))
                    parMoisJour[d.Month][d.Day] = 0;
                parMoisJour[d.Month][d.Day]++;
                
                if (!joursParVehicule.ContainsKey(r.VehId))
                    joursParVehicule[r.VehId] = 0;
                joursParVehicule[r.VehId]++;
                
                d = d.AddDays(1);
            }
        }

        var vehicules = await _db.QueryAsync(
            "SELECT * FROM vehicules WHERE Actif = 1 ORDER BY Marque, Modele", MapVehicule);
        
        var items = reservations.Select(r => new PlanningItem
        {
            ReservationId = r.ReservationId,
            Vehicule = r.Vehicule,
            Employe = r.Employe,
            DateDebut = r.DateDebut,
            DateFin = r.DateFin,
            Statut = r.Statut,
            Motif = r.Motif
        }).ToList();

        return new PlanningAnnuelViewModel
        {
            Annee = annee,
            Vehicules = vehicules,
            ReservationsParMoisJour = parMoisJour,
            JoursReservesParVehicule = joursParVehicule,
            ReservationsPeriode = items
        };
    }

    private (DateTime debut, DateTime fin) GetPeriode(string vue, DateTime date)
    {
        return vue switch
        {
            "Jour" => (date.Date, date.Date.AddDays(1).AddSeconds(-1)),
            "Semaine" => (
                date.Date.AddDays(-(int)date.DayOfWeek + (date.DayOfWeek == DayOfWeek.Sunday ? -6 : 1)),
                date.Date.AddDays(-(int)date.DayOfWeek + (date.DayOfWeek == DayOfWeek.Sunday ? 1 : 7)).AddSeconds(-1)),
            "Mois" => (
                new DateTime(date.Year, date.Month, 1),
                new DateTime(date.Year, date.Month, 1).AddMonths(1).AddSeconds(-1)),
            "Annee" => (
                new DateTime(date.Year, 1, 1),
                new DateTime(date.Year, 12, 31, 23, 59, 59)),
            _ => (date.Date, date.Date.AddMonths(1).AddSeconds(-1))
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

    private Utilisateur MapUtilisateur(SqliteDataReader reader)
    {
        return new Utilisateur
        {
            Id = reader.GetInt32(0),
            Nom = reader.GetString(1),
            Prenom = reader.GetString(2),
            Email = reader.GetString(3),
            MotDePasseHash = reader.GetString(4),
            Role = reader.GetString(5),
            Actif = reader.GetInt32(6) == 1,
            MotDePasseProvisoire = reader.GetInt32(7) == 1,
            DernereConnexion = reader.IsDBNull(8) ? null : DateTime.Parse(reader.GetString(8)),
            EchecsConnexion = reader.GetInt32(9),
            BloqueHasta = reader.IsDBNull(10) ? null : DateTime.Parse(reader.GetString(10)),
            DateCreation = DateTime.Parse(reader.GetString(11))
        };
    }
}
