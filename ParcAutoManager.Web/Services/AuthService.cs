using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;
using ParcAutoManager.Web.Models;

namespace ParcAutoManager.Web.Services;

/// <summary>
/// Service d'authentification avec hachage PBKDF2
/// </summary>
public class AuthService
{
    private readonly DatabaseService _db;
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const int Iterations = 100000;
    private const int MaxFailedAttempts = 5;
    private const int LockoutMinutes = 15;
    private const int MinPasswordLength = 10;

    public AuthService(DatabaseService db)
    {
        _db = db;
    }

    /// <summary>
    /// Hash un mot de passe avec PBKDF2
    /// </summary>
    public string HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            password, salt, Iterations, HashAlgorithmName.SHA256, KeySize);
        
        var hashBytes = new byte[SaltSize + KeySize];
        Array.Copy(salt, 0, hashBytes, 0, SaltSize);
        Array.Copy(hash, 0, hashBytes, SaltSize, KeySize);
        
        return Convert.ToBase64String(hashBytes);
    }

    /// <summary>
    /// Vérifie un mot de passe contre le hash stocké
    /// </summary>
    public bool VerifyPassword(string password, string storedHash)
    {
        try
        {
            var hashBytes = Convert.FromBase64String(storedHash);
            var salt = hashBytes[..SaltSize];
            var storedKey = hashBytes[SaltSize..];
            
            var computedHash = Rfc2898DeriveBytes.Pbkdf2(
                password, salt, Iterations, HashAlgorithmName.SHA256, KeySize);
            
            return CryptographicOperations.FixedTimeEquals(storedKey, computedHash);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Valide la complexité d'un mot de passe
    /// </summary>
    public (bool IsValid, string ErrorMessage) ValidatePassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password))
            return (false, "Le mot de passe ne peut pas être vide.");
        
        if (password.Length < MinPasswordLength)
            return (false, $"Le mot de passe doit contenir au moins {MinPasswordLength} caractères.");
        
        return (true, string.Empty);
    }

    /// <summary>
    /// Tentative de connexion
    /// </summary>
    public async Task<Utilisateur?> LoginAsync(string email, string password, string ipAddress)
    {
        var user = await _db.QueryFirstOrDefaultAsync(
            "SELECT * FROM utilisateurs WHERE Email = $email",
            reader => MapUtilisateur(reader),
            ("$email", email)
        );
        
        if (user == null)
        {
            await LogOperationAsync(null, "CONNEXION_ECHEC", $"Email inexistant: {email}", ipAddress);
            return null;
        }
        
        // Vérifier si le compte est bloqué
        if (user.BloqueHasta.HasValue && user.BloqueHasta.Value > DateTime.UtcNow)
        {
            await LogOperationAsync(user.Id, "CONNEXION_BLOQUE", "Compte bloqué", ipAddress);
            return null;
        }
        
        // Vérifier si le compte est actif
        if (!user.Actif)
        {
            await LogOperationAsync(user.Id, "CONNEXION_REFUSE", "Compte désactivé", ipAddress);
            return null;
        }
        
        // Vérifier le mot de passe
        if (!VerifyPassword(password, user.MotDePasseHash))
        {
            user.EchecsConnexion++;
            
            if (user.EchecsConnexion >= MaxFailedAttempts)
            {
                user.BloqueHasta = DateTime.UtcNow.AddMinutes(LockoutMinutes);
                user.EchecsConnexion = 0;
                await UpdateUserLockoutAsync(user.Id, user.BloqueHasta.Value, 0);
                await LogOperationAsync(user.Id, "COMPTE_BLOQUE", $"Bloqué après {MaxFailedAttempts} échecs", ipAddress);
            }
            else
            {
                await UpdateUserFailedAttemptsAsync(user.Id, user.EchecsConnexion);
            }
            
            await LogOperationAsync(user.Id, "CONNEXION_ECHEC", $"Mot de passe incorrect ({user.EchecsConnexion}/{MaxFailedAttempts})", ipAddress);
            return null;
        }
        
        // Connexion réussie - réinitialiser les compteurs
        await ResetLoginAttemptsAsync(user.Id);
        user.DernereConnexion = DateTime.UtcNow;
        await UpdateLastLoginAsync(user.Id, user.DernereConnexion.Value);
        
        await LogOperationAsync(user.Id, "CONNEXION_REUSSIE", "Connexion réussie", ipAddress);
        return user;
    }

    /// <summary>
    /// Crée le premier administrateur (uniquement depuis localhost)
    /// </summary>
    public async Task<Utilisateur?> CreateFirstAdminAsync(string nom, string prenom, string email, string password, bool isLocalhost)
    {
        if (!isLocalhost)
            throw new UnauthorizedAccessException("La création du premier administrateur est réservée à localhost.");
        
        // Vérifier qu'aucun administrateur n'existe
        var existingAdmin = await _db.QueryFirstOrDefaultAsync(
            "SELECT Id FROM utilisateurs WHERE Role = 'Administrateur' LIMIT 1",
            reader => (int?)reader.GetInt32(0)
        );
        
        if (existingAdmin.HasValue)
            throw new InvalidOperationException("Un administrateur existe déjà.");
        
        var (isValid, error) = ValidatePassword(password);
        if (!isValid)
            throw new ArgumentException(error);
        
        var user = new Utilisateur
        {
            Nom = nom,
            Prenom = prenom,
            Email = email,
            MotDePasseHash = HashPassword(password),
            Role = "Administrateur",
            Actif = true,
            MotDePasseProvisoire = false,
            DateCreation = DateTime.UtcNow
        };
        
        var userId = await _db.ExecuteAsync(@"
            INSERT INTO utilisateurs (Nom, Prenom, Email, MotDePasseHash, Role, Actif, MotDePasseProvisoire, DateCreation)
            VALUES ($nom, $prenom, $email, $hash, $role, $actif, $provisoire, $date);
            SELECT last_insert_rowid();",
            ("$nom", user.Nom),
            ("$prenom", user.Prenom),
            ("$email", user.Email),
            ("$hash", user.MotDePasseHash),
            ("$role", user.Role),
            ("$actif", user.Actif ? 1 : 0),
            ("$provisoire", user.MotDePasseProvisoire ? 1 : 0),
            ("$date", user.DateCreation.ToString("O"))
        );
        
        user.Id = (int)userId;
        await LogOperationAsync(user.Id, "ADMIN_CREE", "Premier administrateur créé", "localhost");
        return user;
    }

    /// <summary>
    /// Change le mot de passe d'un utilisateur
    /// </summary>
    public async Task<bool> ChangePasswordAsync(int userId, string currentPassword, string newPassword, string ipAddress)
    {
        var user = await GetUserByIdAsync(userId);
        if (user == null)
            return false;
        
        if (!VerifyPassword(currentPassword, user.MotDePasseHash))
        {
            await LogOperationAsync(userId, "CHANGEMENT_MDP_ECHEC", "Mot de passe actuel incorrect", ipAddress);
            return false;
        }
        
        var (isValid, error) = ValidatePassword(newPassword);
        if (!isValid)
            throw new ArgumentException(error);
        
        var newHash = HashPassword(newPassword);
        await _db.ExecuteAsync(@"
            UPDATE utilisateurs 
            SET MotDePasseHash = $hash, MotDePasseProvisoire = 0
            WHERE Id = $id",
            ("$hash", newHash),
            ("$id", userId)
        );
        
        await LogOperationAsync(userId, "MOT_DE_PASSE_CHANGE", "Mot de passe modifié", ipAddress);
        return true;
    }

    /// <summary>
    /// Réinitialise le mot de passe (administrateur uniquement)
    /// </summary>
    public async Task<string> ResetPasswordAsync(int targetUserId, int adminId, string ipAddress)
    {
        // Générer un mot de passe provisoire
        var tempPassword = GenerateTemporaryPassword();
        var newHash = HashPassword(tempPassword);
        
        await _db.ExecuteAsync(@"
            UPDATE utilisateurs 
            SET MotDePasseHash = $hash, MotDePasseProvisoire = 1, EchecsConnexion = 0, BloqueHasta = NULL
            WHERE Id = $id",
            ("$hash", newHash),
            ("$id", targetUserId)
        );
        
        await LogOperationAsync(adminId, "MDP_REINITIALISE", $"Mot de passe réinitialisé pour utilisateur {targetUserId}", ipAddress);
        return tempPassword;
    }

    /// <summary>
    /// Récupère un utilisateur par son ID
    /// </summary>
    public async Task<Utilisateur?> GetUserByIdAsync(int id)
    {
        return await _db.QueryFirstOrDefaultAsync(
            "SELECT * FROM utilisateurs WHERE Id = $id",
            reader => MapUtilisateur(reader),
            ("$id", id)
        );
    }

    /// <summary>
    /// Vérifie si l'utilisateur a les droits demandés
    /// </summary>
    public bool HasRole(Utilisateur user, params string[] allowedRoles)
    {
        return allowedRoles.Contains(user.Role);
    }

    /// <summary>
    /// Génère un mot de passe temporaire
    /// </summary>
    private string GenerateTemporaryPassword()
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789!@#$%";
        var random = new byte[12];
        RandomNumberGenerator.Fill(random);
        var password = new StringBuilder(12);
        foreach (var b in random)
        {
            password.Append(chars[b % chars.Length]);
        }
        return password.ToString();
    }

    private async Task LogOperationAsync(int? userId, string action, string details, string ipAddress)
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

    private async Task UpdateUserFailedAttemptsAsync(int userId, int attempts)
    {
        await _db.ExecuteAsync(
            "UPDATE utilisateurs SET EchecsConnexion = $attempts WHERE Id = $id",
            ("$attempts", attempts),
            ("$id", userId)
        );
    }

    private async Task UpdateUserLockoutAsync(int userId, DateTime blockedUntil, int attempts)
    {
        await _db.ExecuteAsync(@"
            UPDATE utilisateurs 
            SET BloqueHasta = $until, EchecsConnexion = $attempts 
            WHERE Id = $id",
            ("$until", blockedUntil.ToString("O")),
            ("$attempts", attempts),
            ("$id", userId)
        );
    }

    private async Task ResetLoginAttemptsAsync(int userId)
    {
        await _db.ExecuteAsync(@"
            UPDATE utilisateurs 
            SET EchecsConnexion = 0, BloqueHasta = NULL 
            WHERE Id = $id",
            ("$id", userId)
        );
    }

    private async Task UpdateLastLoginAsync(int userId, DateTime lastLogin)
    {
        await _db.ExecuteAsync(
            "UPDATE utilisateurs SET DernereConnexion = $date WHERE Id = $id",
            ("$date", lastLogin.ToString("O")),
            ("$id", userId)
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
}
