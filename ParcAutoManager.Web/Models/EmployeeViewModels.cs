using System.ComponentModel.DataAnnotations;

namespace ParcAutoManager.Web.Models;

public class EmployeIndexViewModel
{
    public List<Utilisateur> Employes { get; set; } = new();
    public string? SuccessMessage { get; set; }
    public string? TemporaryPassword { get; set; }
    public string? TemporaryPasswordEmail { get; set; }
}

public class EmployeCreateViewModel
{
    [Required(ErrorMessage = "Le nom est obligatoire")]
    [Display(Name = "Nom")]
    [MaxLength(100)]
    public string Nom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le prénom est obligatoire")]
    [Display(Name = "Prénom")]
    [MaxLength(100)]
    public string Prenom { get; set; } = string.Empty;

    [Required(ErrorMessage = "L'email est obligatoire")]
    [EmailAddress(ErrorMessage = "Format d'email invalide")]
    [Display(Name = "Email")]
    [MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le rôle est obligatoire")]
    [Display(Name = "Rôle")]
    public string Role { get; set; } = " Employe";

    [Display(Name = "Compte actif")]
    public bool Actif { get; set; } = true;
}

public class EmployeEditViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire")]
    [Display(Name = "Nom")]
    [MaxLength(100)]
    public string Nom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le prénom est obligatoire")]
    [Display(Name = "Prénom")]
    [MaxLength(100)]
    public string Prenom { get; set; } = string.Empty;

    [Required(ErrorMessage = "L'email est obligatoire")]
    [EmailAddress(ErrorMessage = "Format d'email invalide")]
    [Display(Name = "Email")]
    [MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le rôle est obligatoire")]
    [Display(Name = "Rôle")]
    public string Role { get; set; } = string.Empty;

    [Display(Name = "Compte actif")]
    public bool Actif { get; set; } = true;
}

public class EmployeDetailsViewModel
{
    public Utilisateur Employe { get; set; } = new();
    public List<Reservation>Reservations { get; set; } = new();
    public List<Incident> Incidents { get; set; } = new();
}

public class ResetPasswordViewModel
{
    public int UserId { get; set; }
    public string NomComplet { get; set; } = string.Empty;
}

public class ToggleActiveViewModel
{
    public int UserId { get; set; }
    public string NomComplet { get; set; } = string.Empty;
    public bool Actif { get; set; }
}
