using Microsoft.Data.Sqlite;
using ParcAutoManager.Web.Models;

namespace ParcAutoManager.Web.Services;

/// <summary>
/// Service de gestion des employés (comptes utilisateurs)
/// </summary>
public class EmployeeService
{
    private readonly DatabaseService _db;
    private readonly AuthService _authService;

    public EmployeeService(DatabaseService db, AuthService authService)
    {
        _db = db;
        _authService = authService;
    }

    /// <summary>
    /// Récupère tous les employés
    /// </summary>
    public async Task<List<Utilisateur>> GetAllEmployeesAsync()
    {
        return await _db.QueryAsync(
            "SELECT * FROM utilisateurs ORDER BY Nom, Prenom",
            MapUtilisateur
        );
    }

    /// <summary>
    /// Récupère un employé par son ID
    /// </summary>
    public async Task<Utilisateur?> GetEmployeeByIdAsync(int id)
    {
        return await _db.QueryFirstOrDefaultAsync(
            "SELECT * FROM utilisateurs WHERE Id = $id",
            MapUtilisateur,
            ("$id", id)
        );
    }

    /// <summary>
    /// Crée un nouvel employé avec mot de passe provisoire
    /// </summary>
    public async Task<(Utilisateur? User, string TemporaryPassword)> CreateEmployeeAsync(
        EmployeCreateViewModel model, int createdById, string ipAddress)
    {
        // Vérifier que l'email n'existe pas déjà
        var existing = await _db.QueryFirstOrDefaultAsync(
            "SELECT Id FROM utilisateurs WHERE Email = $email",
            reader => (int?)reader.GetInt32(0),
            ("$email", model.Email)
        );
        
        if (existing.HasValue)
            throw new InvalidOperationException("Un utilisateur avec cet email existe déjà.");
        
        // Générer un mot de passe temporaire
        var tempPassword = GenerateTemporaryPassword();
        var passwordHash = _authService.HashPassword(tempPassword);
        
        var userId = await _db.ExecuteAsync(@"
            INSERT INTO utilisateurs (Nom, Prenom, Email, MotDePasseHash, Role, Actif, MotDePasseProvisoire, DateCreation)
            VALUES ($nom, $prenom, $email, $hash, $role, $actif, 1, $date);
            SELECT last_insert_rowid();",
            ("$nom", model.Nom),
            ("$prenom", model.Prenom),
            ("$email", model.Email),
            ("$hash", passwordHash),
            ("$role", model.Role),
            ("$actif", model.Actif ? 1 : 0),
            ("$date", DateTime.UtcNow.ToString("O"))
        );
        
        var user = await GetEmployeeByIdAsync((int)userId);
        
        await LogOperationAsync(createdById, "EMPLOYE_CREE", $"Employé créé: {model.Prenom} {model.Nom} ({model.Email})", ipAddress);
        
        return (user, tempPassword);
    }

    /// <summary>
    /// Modifie un employé
    /// </summary>
    public async Task<bool> UpdateEmployeeAsync(EmployeEditViewModel model, int modifiedById, string ipAddress)
    {
        var existing = await GetEmployeeByIdAsync(model.Id);
        if (existing == null)
            return false;
        
        // Protection : un admin ne peut pas se désactiver lui-même
        if (model.Id == modifiedById && !model.Actif)
            throw new InvalidOperationException("Vous ne pouvez pas désactiver votre propre compte.");
        
        // Protection : un admin ne peut pas se retirer son rôle admin
        if (model.Id == modifiedById && model.Role != "Administrateur" && existing.Role == "Administrateur")
            throw new InvalidOperationException("Vous ne pouvez pas retirer votre propre rôle administrateur.");
        
        // Vérifier que l'email n'est pas déjà utilisé par un autre utilisateur
        var emailTaken = await _db.QueryFirstOrDefaultAsync(
            "SELECT Id FROM utilisateurs WHERE Email = $email AND Id != $id",
            reader => (int?)reader.GetInt32(0),
            ("$email", model.Email),
            ("$id", model.Id)
        );
        
        if (emailTaken.HasValue)
            throw new InvalidOperationException("Cet email est déjà utilisé par un autre utilisateur.");
        
        await _db.ExecuteAsync(@"
            UPDATE utilisateurs 
            SET Nom = $nom, Prenom = $prenom, Email = $email, Role = $role, Actif = $actif
            WHERE Id = $id",
            ("$nom", model.Nom),
            ("$prenom", model.Prenom),
            ("$email", model.Email),
            ("$role", model.Role),
            ("$actif", model.Actif ? 1 : 0),
            ("$id", model.Id)
        );
        
        await LogOperationAsync(modifiedById, "EMPLOYE_MODIFIE", $"Employé modifié: {model.Prenom} {model.Nom} (ID: {model.Id})", ipAddress);
        return true;
    }

    /// <summary>
    /// Active ou désactive un employé
    /// </summary>
    public async Task<bool> ToggleActiveAsync(int userId, bool actif, int modifiedById, string ipAddress)
    {
        var user = await GetEmployeeByIdAsync(userId);
        if (user == null)
            return false;
        
        // Protection : un admin ne peut pas se désactiver lui-même
        if (userId == modifiedById && !actif)
            throw new InvalidOperationException("Vous ne pouvez pas désactiver votre propre compte.");
        
        await _db.ExecuteAsync(
            "UPDATE utilisateurs SET Actif = $actif WHERE Id = $id",
            ("$actif", actif ? 1 : 0),
            ("$id", userId)
        );
        
        var action = actif ? "EMPLOYE_REACTIVE" : "EMPLOYE_DESACTIVE";
        await LogOperationAsync(modifiedById, action, $"Employé {(actif ? "réactivé" : "désactivé")}: {user.Prenom} {user.Nom} (ID: {userId})", ipAddress);
        return true;
    }

    /// <summary>
    /// Réinitialise le mot de passe d'un employé
    /// </summary>
    public async Task<string> ResetPasswordAsync(int userId, int resetById, string ipAddress)
    {
        var user = await GetEmployeeByIdAsync(userId);
        if (user == null)
            throw new InvalidOperationException("Utilisateur introuvable.");
        
        var tempPassword = await _authService.ResetPasswordAsync(userId, resetById, ipAddress);
        await LogOperationAsync(resetById, "MDP_REINITIALISE", $"Mot de passe réinitialisé pour: {user.Prenom} {user.Nom} (ID: {userId})", ipAddress);
        return tempPassword;
    }

    /// <summary>
    /// Récupère les réservations d'un employé
    /// </summary>
    public async Task<List<Reservation>> GetEmployeeReservationsAsync(int employeeId)
    {
        return await _db.QueryAsync(
            @"SELECT * FROM reservations WHERE EmployeId = $id ORDER BY DateDebut DESC",
            MapReservation,
            ("$id", employeeId)
        );
    }

    /// <summary>
    /// Récupère les incidents déclarés par un employé
    /// </summary>
    public async Task<List<Incident>> GetEmployeeIncidentsAsync(int employeeId)
    {
        return await _db.QueryAsync(
            @"SELECT * FROM incidents WHERE DeclareParId = $id ORDER BY DateDeclaration DESC",
            MapIncident,
            ("$id", employeeId)
        );
    }

    private string GenerateTemporaryPassword()
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789!@#$%";
        var random = new byte[12];
        System.Security.Cryptography.RandomNumberGenerator.Fill(random);
        var password = new System.Text.StringBuilder(12);
        foreach (var b in random)
        {
            password.Append(chars[b % chars.Length]);
        }
        return password.ToString();
    }

    private async Task LogOperationAsync(int userId, string action, string details, string ipAddress)
    {
        await _db.ExecuteAsync(@"
            INSERT INTO journal_operations (UtilisateurId, Action, Details, AdresseIp, DateOperation)
            VALUES ($userId, $action, $details, $ip, $date)",
            ("$userId", userId),
            ("$action", action),
            ("$details", details),
            ("$ip", ipAddress),
            ("$date", DateTime.UtcNow.ToString("O"))
        );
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
