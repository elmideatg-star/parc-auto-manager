using System.ComponentModel.DataAnnotations;

namespace ParcAutoManager.Web.Models;

public class ReservationIndexViewModel
{
    public List<ReservationListItem> Reservations { get; set; } = new();
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
}

public class ReservationListItem
{
    public int Id { get; set; }
    public string Vehicule { get; set; } = string.Empty;
    public string Employe { get; set; } = string.Empty;
    public DateTime DateDebut { get; set; }
    public DateTime DateFin { get; set; }
    public string Statut { get; set; } = string.Empty;
    public string Motif { get; set; } = string.Empty;
}

public class ReservationCreateViewModel
{
    [Required(ErrorMessage = "Le véhicule est obligatoire")]
    [Display(Name = "Véhicule")]
    public int VehiculeId { get; set; }

    [Required(ErrorMessage = "L'employé est obligatoire")]
    [Display(Name = "Employé")]
    public int EmployeId { get; set; }

    [Required(ErrorMessage = "La date de début est obligatoire")]
    [Display(Name = "Date et heure de début")]
    [DataType(DataType.DateTime)]
    public DateTime DateDebut { get; set; } = DateTime.Now.AddHours(1);

    [Required(ErrorMessage = "La date de fin est obligatoire")]
    [Display(Name = "Date et heure de fin")]
    [DataType(DataType.DateTime)]
    public DateTime DateFin { get; set; } = DateTime.Now.AddHours(3);

    [Required(ErrorMessage = "Le motif est obligatoire")]
    [Display(Name = "Motif")]
    [MaxLength(500)]
    public string Motif { get; set; } = string.Empty;

    [Display(Name = "Destination (facultatif)")]
    [MaxLength(200)]
    public string? Destination { get; set; }

    [Display(Name = "Commentaire (facultatif)")]
    [MaxLength(1000)]
    public string? Commentaire { get; set; }

    public List<Vehicule> VehiculesDisponibles { get; set; } = new();
    public List<Utilisateur> Employes { get; set; } = new();
}

public class ReservationEditViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le véhicule est obligatoire")]
    [Display(Name = "Véhicule")]
    public int VehiculeId { get; set; }

    [Required(ErrorMessage = "L'employé est obligatoire")]
    [Display(Name = "Employé")]
    public int EmployeId { get; set; }

    [Required(ErrorMessage = "La date de début est obligatoire")]
    [Display(Name = "Date et heure de début")]
    [DataType(DataType.DateTime)]
    public DateTime DateDebut { get; set; }

    [Required(ErrorMessage = "La date de fin est obligatoire")]
    [Display(Name = "Date et heure de fin")]
    [DataType(DataType.DateTime)]
    public DateTime DateFin { get; set; }

    [Required(ErrorMessage = "Le motif est obligatoire")]
    [Display(Name = "Motif")]
    [MaxLength(500)]
    public string Motif { get; set; } = string.Empty;

    [Display(Name = "Destination")]
    [MaxLength(200)]
    public string? Destination { get; set; }

    [Display(Name = "Commentaire")]
    [MaxLength(1000)]
    public string? Commentaire { get; set; }

    [Required(ErrorMessage = "Le statut est obligatoire")]
    [Display(Name = "Statut")]
    public string Statut { get; set; } = string.Empty;

    public List<Vehicule> Vehicules { get; set; } = new();
    public List<Utilisateur> Employes { get; set; } = new();
}

public class ReservationDetailsViewModel
{
    public Reservation Reservation { get; set; } = new();
    public Vehicule? Vehicule { get; set; }
    public Utilisateur? Employe { get; set; }
    public Utilisateur? CreePar { get; set; }
    public Utilisateur? ValidePar { get; set; }
    public List<SuiviReservation> Historique { get; set; } = new();
}

public class DepartureViewModel
{
    public int ReservationId { get; set; }

    [Required(ErrorMessage = "Le kilométrage est obligatoire")]
    [Range(0, int.MaxValue, ErrorMessage = "Kilométrage invalide")]
    [Display(Name = "Kilométrage au départ")]
    public int KilometrageDepart { get; set; }

    [Display(Name = "Date du départ")]
    [DataType(DataType.DateTime)]
    public DateTime DateDepart { get; set; } = DateTime.Now;

    [Display(Name = "État du véhicule au départ")]
    [MaxLength(500)]
    public string? EtatDepart { get; set; }

    [Display(Name = "Observations")]
    [MaxLength(1000)]
    public string? ObservationsDepart { get; set; }

    public List<IFormFile> Photos { get; set; } = new();
}

public class ReturnViewModel
{
    public int ReservationId { get; set; }

    [Required(ErrorMessage = "Le kilométrage est obligatoire")]
    [Range(0, int.MaxValue, ErrorMessage = "Kilométrage invalide")]
    [Display(Name = "Kilométrage au retour")]
    public int KilometrageRetour { get; set; }

    [Display(Name = "Date du retour")]
    [DataType(DataType.DateTime)]
    public DateTime DateRetour { get; set; } = DateTime.Now;

    [Display(Name = "État du véhicule au retour")]
    [MaxLength(500)]
    public string? EtatRetour { get; set; }

    [Display(Name = "Observations")]
    [MaxLength(1000)]
    public string? ObservationsRetour { get; set; }

    public bool DeclarerIncident { get; set; }
    public List<IFormFile> Photos { get; set; } = new();
}
