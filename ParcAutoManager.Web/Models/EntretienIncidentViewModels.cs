using System.ComponentModel.DataAnnotations;

namespace ParcAutoManager.Web.Models;

public class EntretienCreateViewModel
{
    [Required(ErrorMessage = "Le véhicule est obligatoire")]
    [Display(Name = "Véhicule")]
    public int VehiculeId { get; set; }

    [Required(ErrorMessage = "La nature est obligatoire")]
    [Display(Name = "Nature de l'entretien")]
    public string Nature { get; set; } = string.Empty;

    [Required(ErrorMessage = "La date est obligatoire")]
    [Display(Name = "Date")]
    [DataType(DataType.Date)]
    public DateTime Date { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "Le kilométrage est obligatoire")]
    [Display(Name = "Kilométrage")]
    [Range(0, int.MaxValue)]
    public int Kilometrage { get; set; }

    [Required(ErrorMessage = "Le coût est obligatoire")]
    [Display(Name = "Coût (€)")]
    [Range(0, double.MaxValue)]
    public decimal Cout { get; set; }

    [Display(Name = "Garage")]
    [MaxLength(200)]
    public string? Garage { get; set; }

    [Display(Name = "Prochaine échéance")]
    [DataType(DataType.Date)]
    public DateTime? ProchaineEcheance { get; set; }

    [Display(Name = "Immobiliser le véhicule")]
    public bool ImmobiliseVehicule { get; set; }

    public List<Vehicule> Vehicules { get; set; } = new();
}

public class IncidentCreateViewModel
{
    [Required(ErrorMessage = "Le véhicule est obligatoire")]
    [Display(Name = "Véhicule")]
    public int VehiculeId { get; set; }

    [Required(ErrorMessage = "Le type est obligatoire")]
    [Display(Name = "Type d'incident")]
    public string Type { get; set; } = string.Empty;

    [Required(ErrorMessage = "La priorité est obligatoire")]
    [Display(Name = "Priorité")]
    public string Priorite { get; set; } = "Moyenne";

    [Required(ErrorMessage = "La description est obligatoire")]
    [Display(Name = "Description")]
    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    public List<Vehicule> Vehicules { get; set; } = new();
}

public class IncidentEditViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "La priorité est obligatoire")]
    [Display(Name = "Priorité")]
    public string Priorite { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le statut est obligatoire")]
    [Display(Name = "Statut")]
    public string Statut { get; set; } = string.Empty;

    [Display(Name = "Description")]
    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;
}

public class EntretiensIndexViewModel
{
    public List<Entretien> Entretiens { get; set; } = new();
    public List<Vehicule> Vehicules { get; set; } = new();
    public List<alerteEcheance> Alertes { get; set; } = new();
}

public class alerteEcheance
{
    public int VehiculeId { get; set; }
    public string Vehicule { get; set; } = string.Empty;
    public string TypeEcheance { get; set; } = string.Empty;
    public DateTime Echeance { get; set; }
    public int JoursRestants { get; set; }
}

public class IncidentsIndexViewModel
{
    public List<Incident> Incidents { get; set; } = new();
    public string? SuccessMessage { get; set; }
}
