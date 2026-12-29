namespace ParcAutoManager.Web.Models;

/// <summary>
/// Représente un utilisateur du système
/// </summary>
public class Utilisateur
{
    public int Id { get; set; }
    public string Nom { get; set; } = string.Empty;
    public string Prenom { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string MotDePasseHash { get; set; } = string.Empty;
    public string Role { get; set; } = "Employe"; // Administrateur, Responsable, Employe
    public bool Actif { get; set; } = true;
    public bool MotDePasseProvisoire { get; set; } = false;
    public DateTime? DernereConnexion { get; set; }
    public int EchecsConnexion { get; set; } = 0;
    public DateTime? BloqueHasta { get; set; }
    public DateTime DateCreation { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Représente un véhicule du parc automobile
/// </summary>
public class Vehicule
{
    public int Id { get; set; }
    public string Immatriculation { get; set; } = string.Empty;
    public string Marque { get; set; } = string.Empty;
    public string Modele { get; set; } = string.Empty;
    public int Annee { get; set; }
    public string Couleur { get; set; } = string.Empty;
    public int KilometrageActuel { get; set; } = 0;
    public bool Actif { get; set; } = true;
    public bool EnMaintenance { get; set; } = false;
    public string? PhotoPath { get; set; }
    public DateTime DateCreation { get; set; } = DateTime.UtcNow;
    public DateTime? DateDesactivation { get; set; }
}

/// <summary>
/// Représente une réservation de véhicule
/// </summary>
public class Reservation
{
    public int Id { get; set; }
    public int VehiculeId { get; set; }
    public int EmployeId { get; set; }
    public DateTime DateDebut { get; set; }
    public DateTime DateFin { get; set; }
    public string Motif { get; set; } = string.Empty;
    public string? Destination { get; set; }
    public string? Commentaire { get; set; }
    public string Statut { get; set; } = "EnAttente"; // EnAttente, Validee, Refusee, Annulee, Terminee
    public DateTime DateCreation { get; set; } = DateTime.UtcNow;
    public int? CreeParId { get; set; }
    public DateTime? DateValidation { get; set; }
    public int? ValideParId { get; set; }
}

/// <summary>
/// Historique des modifications d'une réservation
/// </summary>
public class SuiviReservation
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    public int UtilisateurId { get; set; }
    public DateTime DateModification { get; set; } = DateTime.UtcNow;
    public string Action { get; set; } = string.Empty; // Creation, Modification, Validation, Refus, Annulation
    public string? Avant { get; set; }
    public string? Apres { get; set; }
}

/// <summary>
/// Représente un entretien de véhicule
/// </summary>
public class Entretien
{
    public int Id { get; set; }
    public int VehiculeId { get; set; }
    public string Nature { get; set; } = string.Empty; // Vidange, Revision, Pneumatiques, Autre
    public DateTime Date { get; set; }
    public int Kilometrage { get; set; }
    public decimal Cout { get; set; }
    public string? Garage { get; set; }
    public DateTime? ProchaineEcheance { get; set; }
    public bool ImmobiliseVehicule { get; set; } = false;
    public string? FacturePath { get; set; }
    public DateTime DateCreation { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Représente un incident déclaré
/// </summary>
public class Incident
{
    public int Id { get; set; }
    public int VehiculeId { get; set; }
    public int DeclareParId { get; set; }
    public string Type { get; set; } = string.Empty; // Degats, Accident, Panne, Mecanique, Proprete, Autre
    public string Priorite { get; set; } = "Moyenne"; // Basse, Moyenne, Haute, Critique
    public string Statut { get; set; } = "Nouveau"; // Nouveau, EnCours, Resolu
    public string Description { get; set; } = string.Empty;
    public DateTime DateDeclaration { get; set; } = DateTime.UtcNow;
    public DateTime? DateResolution { get; set; }
    public int? ResoluParId { get; set; }
}

/// <summary>
/// Représente un fichier joint
/// </summary>
public class Fichier
{
    public int Id { get; set; }
    public string NomOriginal { get; set; } = string.Empty;
    public string CheminStockage { get; set; } = string.Empty;
    public string TypeMime { get; set; } = string.Empty;
    public long Taille { get; set; }
    public DateTime DateUpload { get; set; } = DateTime.UtcNow;
    public int UploadParId { get; set; }
    public string? EntiteLieeType { get; set; } // Reservation, Incident, Entretien
    public int? EntiteLieeId { get; set; }
}

/// <summary>
/// Journal des opérations sensibles
/// </summary>
public class JournalOperation
{
    public int Id { get; set; }
    public int? UtilisateurId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? Details { get; set; }
    public string? AdresseIp { get; set; }
    public DateTime DateOperation { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Paramètres de l'application
/// </summary>
public class Parametre
{
    public int Id { get; set; }
    public string Cle { get; set; } = string.Empty;
    public string Valeur { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime DateModification { get; set; } = DateTime.UtcNow;
}
