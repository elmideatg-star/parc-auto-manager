using System.ComponentModel.DataAnnotations;

namespace ParcAutoManager.Web.Models;

public class VehiculeIndexViewModel
{
    public List<Vehicule> Vehicules { get; set; } = new();
    public string? SuccessMessage { get; set; }
}

public class VehiculeCreateViewModel
{
    [Required(ErrorMessage = "L'immatriculation est obligatoire")]
    [Display(Name = "Immatriculation")]
    [MaxLength(20)]
    public string Immatriculation { get; set; } = string.Empty;

    [Required(ErrorMessage = "La marque est obligatoire")]
    [Display(Name = "Marque")]
    [MaxLength(50)]
    public string Marque { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le modèle est obligatoire")]
    [Display(Name = "Modèle")]
    [MaxLength(50)]
    public string Modele { get; set; } = string.Empty;

    [Required(ErrorMessage = "L'année est obligatoire")]
    [Range(1990, 2100, ErrorMessage = "Année invalide")]
    [Display(Name = "Année")]
    public int Annee { get; set; } = DateTime.Now.Year;

    [Required(ErrorMessage = "La couleur est obligatoire")]
    [Display(Name = "Couleur")]
    [MaxLength(30)]
    public string Couleur { get; set; } = string.Empty;

    [Display(Name = "Kilométrage actuel")]
    [Range(0, int.MaxValue, ErrorMessage = "Kilométrage invalide")]
    public int KilometrageActuel { get; set; } = 0;

    [Display(Name = "Véhicule actif")]
    public bool Actif { get; set; } = true;

    [Display(Name = "En maintenance")]
    public bool EnMaintenance { get; set; } = false;

    public IFormFile? Photo { get; set; }
}

public class VehiculeEditViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "L'immatriculation est obligatoire")]
    [Display(Name = "Immatriculation")]
    [MaxLength(20)]
    public string Immatriculation { get; set; } = string.Empty;

    [Required(ErrorMessage = "La marque est obligatoire")]
    [Display(Name = "Marque")]
    [MaxLength(50)]
    public string Marque { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le modèle est obligatoire")]
    [Display(Name = "Modèle")]
    [MaxLength(50)]
    public string Modele { get; set; } = string.Empty;

    [Required(ErrorMessage = "L'année est obligatoire")]
    [Range(1990, 2100, ErrorMessage = "Année invalide")]
    [Display(Name = "Année")]
    public int Annee { get; set; }

    [Required(ErrorMessage = "La couleur est obligatoire")]
    [Display(Name = "Couleur")]
    [MaxLength(30)]
    public string Couleur { get; set; } = string.Empty;

    [Display(Name = "Kilométrage actuel")]
    [Range(0, int.MaxValue, ErrorMessage = "Kilométrage invalide")]
    public int KilometrageActuel { get; set; }

    [Display(Name = "Véhicule actif")]
    public bool Actif { get; set; } = true;

    [Display(Name = "En maintenance")]
    public bool EnMaintenance { get; set; } = false;

    public string? PhotoPath { get; set; }
    public IFormFile? Photo { get; set; }
}

public class VehiculeDetailsViewModel
{
    public Vehicule Vehicule { get; set; } = new();
    public List<Reservation> Reservations { get; set; } = new();
    public List<Entretien> Entretiens { get; set; } = new();
    public List<Incident> Incidents { get; set; } = new();
    public string StatutCalcule => Vehicule.EnMaintenance ? "En maintenance" : 
        !Vehicule.Actif ? "Indisponible" : "Disponible";
}
