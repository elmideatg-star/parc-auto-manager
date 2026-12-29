namespace ParcAutoManager.Web.Models;

public class PlanningViewModel
{
    public string Vue { get; set; } = "Mois"; // Jour, Semaine, Mois, Annee
    public DateTime DateReference { get; set; } = DateTime.Today;
    public int? VehiculeId { get; set; }
    public int? EmployeId { get; set; }
    public List<Vehicule> Vehicules { get; set; } = new();
    public List<Utilisateur> Employes { get; set; } = new();
    public List<PlanningItem> Items { get; set; } = new();
    public Dictionary<string, List<PlanningItem>> ItemsParJour { get; set; } = new();
}

public class PlanningItem
{
    public int ReservationId { get; set; }
    public string Vehicule { get; set; } = string.Empty;
    public string Employe { get; set; } = string.Empty;
    public DateTime DateDebut { get; set; }
    public DateTime DateFin { get; set; }
    public string Statut { get; set; } = string.Empty;
    public string Motif { get; set; } = string.Empty;
    public string Couleur => Statut switch
    {
        "Validee" => "#28a745",
        "EnAttente" => "#ffc107",
        "Refusee" => "#dc3545",
        "Annulee" => "#6c757d",
        "Terminee" => "#17a2b8",
        _ => "#6c757d"
    };
}

public class PlanningAnnuelViewModel
{
    public int Annee { get; set; } = DateTime.Now.Year;
    public List<Vehicule> Vehicules { get; set; } = new();
    public Dictionary<int, Dictionary<int, int>> ReservationsParMoisJour { get; set; } = new();
    public Dictionary<int, int> JoursReservesParVehicule { get; set; } = new();
    public List<PlanningItem> ReservationsPeriode { get; set; } = new();
}
