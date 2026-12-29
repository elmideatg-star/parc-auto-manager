using Microsoft.Data.Sqlite;

namespace ParcAutoManager.Web.Services;

/// <summary>
/// Service de gestion de la base de données SQLite
/// </summary>
public class DatabaseService
{
    private readonly string _connectionString;
    private readonly string _dataDirectory;

    public DatabaseService(IConfiguration configuration, IWebHostEnvironment environment)
    {
        var configDataDirectory = configuration["DataDirectory"];
        _dataDirectory = !string.IsNullOrWhiteSpace(configDataDirectory)
            ? configDataDirectory
            : Path.Combine(Path.GetTempPath(), "ParcAutoManager");
        
        // Vérifier que le dossier de données n'est pas dans le dossier du programme
        var programDir = AppDomain.CurrentDomain.BaseDirectory;
        if (_dataDirectory.StartsWith(programDir, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Le dossier de données ne doit pas être dans le dossier du programme.");
        }
        
        Directory.CreateDirectory(_dataDirectory);
        
        var dbPath = Path.Combine(_dataDirectory, "parcauto.db");
        _connectionString = $"Data Source={dbPath};Cache=Shared";
        
        InitializeDatabase();
    }

    public string GetConnectionString() => _connectionString;
    public string GetDataDirectory() => _dataDirectory;

    private SqliteConnection CreateConnection()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }

    private void InitializeDatabase()
    {
        using var connection = CreateConnection();
        using var command = connection.CreateCommand();
        
        command.CommandText = @"
            -- Table des utilisateurs
            CREATE TABLE IF NOT EXISTS utilisateurs (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Nom TEXT NOT NULL,
                Prenom TEXT NOT NULL,
                Email TEXT NOT NULL UNIQUE,
                MotDePasseHash TEXT NOT NULL,
                Role TEXT NOT NULL DEFAULT 'Employe',
                Actif INTEGER NOT NULL DEFAULT 1,
                MotDePasseProvisoire INTEGER NOT NULL DEFAULT 0,
                DernereConnexion TEXT,
                EchecsConnexion INTEGER NOT NULL DEFAULT 0,
                BloqueHasta TEXT,
                DateCreation TEXT NOT NULL
            );
            
            -- Table des véhicules
            CREATE TABLE IF NOT EXISTS vehicules (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Immatriculation TEXT NOT NULL UNIQUE,
                Marque TEXT NOT NULL,
                Modele TEXT NOT NULL,
                Annee INTEGER NOT NULL,
                Couleur TEXT NOT NULL,
                KilometrageActuel INTEGER NOT NULL DEFAULT 0,
                Actif INTEGER NOT NULL DEFAULT 1,
                EnMaintenance INTEGER NOT NULL DEFAULT 0,
                PhotoPath TEXT,
                DateCreation TEXT NOT NULL,
                DateDesactivation TEXT
            );
            
            -- Table des réservations
            CREATE TABLE IF NOT EXISTS reservations (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                VehiculeId INTEGER NOT NULL,
                EmployeId INTEGER NOT NULL,
                DateDebut TEXT NOT NULL,
                DateFin TEXT NOT NULL,
                Motif TEXT NOT NULL,
                Destination TEXT,
                Commentaire TEXT,
                Statut TEXT NOT NULL DEFAULT 'EnAttente',
                DateCreation TEXT NOT NULL,
                CreeParId INTEGER,
                DateValidation TEXT,
                ValideParId INTEGER,
                FOREIGN KEY (VehiculeId) REFERENCES vehicules(Id),
                FOREIGN KEY (EmployeId) REFERENCES utilisateurs(Id),
                FOREIGN KEY (CreeParId) REFERENCES utilisateurs(Id),
                FOREIGN KEY (ValideParId) REFERENCES utilisateurs(Id)
            );
            
            -- Table de suivi des réservations (historique)
            CREATE TABLE IF NOT EXISTS suivi_reservations (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ReservationId INTEGER NOT NULL,
                UtilisateurId INTEGER NOT NULL,
                DateModification TEXT NOT NULL,
                Action TEXT NOT NULL,
                Avant TEXT,
                Apres TEXT,
                FOREIGN KEY (ReservationId) REFERENCES reservations(Id),
                FOREIGN KEY (UtilisateurId) REFERENCES utilisateurs(Id)
            );
            
            -- Table des entretiens
            CREATE TABLE IF NOT EXISTS entretiens (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                VehiculeId INTEGER NOT NULL,
                Nature TEXT NOT NULL,
                Date TEXT NOT NULL,
                Kilometrage INTEGER NOT NULL,
                Cout REAL NOT NULL,
                Garage TEXT,
                ProchaineEcheance TEXT,
                ImmobiliseVehicule INTEGER NOT NULL DEFAULT 0,
                FacturePath TEXT,
                DateCreation TEXT NOT NULL,
                FOREIGN KEY (VehiculeId) REFERENCES vehicules(Id)
            );
            
            -- Table des incidents
            CREATE TABLE IF NOT EXISTS incidents (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                VehiculeId INTEGER NOT NULL,
                DeclareParId INTEGER NOT NULL,
                Type TEXT NOT NULL,
                Priorite TEXT NOT NULL DEFAULT 'Moyenne',
                Statut TEXT NOT NULL DEFAULT 'Nouveau',
                Description TEXT NOT NULL,
                DateDeclaration TEXT NOT NULL,
                DateResolution TEXT,
                ResoluParId INTEGER,
                FOREIGN KEY (VehiculeId) REFERENCES vehicules(Id),
                FOREIGN KEY (DeclareParId) REFERENCES utilisateurs(Id),
                FOREIGN KEY (ResoluParId) REFERENCES utilisateurs(Id)
            );
            
            -- Table des fichiers joints
            CREATE TABLE IF NOT EXISTS fichiers (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                NomOriginal TEXT NOT NULL,
                CheminStockage TEXT NOT NULL,
                TypeMime TEXT NOT NULL,
                Taille INTEGER NOT NULL,
                DateUpload TEXT NOT NULL,
                UploadParId INTEGER NOT NULL,
                EntiteLieeType TEXT,
                EntiteLieeId INTEGER,
                FOREIGN KEY (UploadParId) REFERENCES utilisateurs(Id)
            );
            
            -- Table du journal des opérations
            CREATE TABLE IF NOT EXISTS journal_operations (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                UtilisateurId INTEGER,
                Action TEXT NOT NULL,
                Details TEXT,
                AdresseIp TEXT,
                DateOperation TEXT NOT NULL,
                FOREIGN KEY (UtilisateurId) REFERENCES utilisateurs(Id)
            );
            
            -- Table des paramètres
            CREATE TABLE IF NOT EXISTS parametres (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Cle TEXT NOT NULL UNIQUE,
                Valeur TEXT NOT NULL,
                Description TEXT,
                DateModification TEXT NOT NULL
            );
            
            -- Index pour améliorer les performances
            CREATE INDEX IF NOT EXISTS idx_reservations_vehicule ON reservations(VehiculeId);
            CREATE INDEX IF NOT EXISTS idx_reservations_dates ON reservations(DateDebut, DateFin);
            CREATE INDEX IF NOT EXISTS idx_reservations_employe ON reservations(EmployeId);
            CREATE INDEX IF NOT EXISTS idx_incidents_vehicule ON incidents(VehiculeId);
            CREATE INDEX IF NOT EXISTS idx_entretiens_vehicule ON entretiens(VehiculeId);
        ";
        
        command.ExecuteNonQuery();
        
        // Insérer les paramètres par défaut
        InsertDefaultParameters(connection);
    }

    private void InsertDefaultParameters(SqliteConnection connection)
    {
        var parameters = new (string Cle, string Valeur, string Description)[]
        {
            ("ModeReservation", "AvecValidation", "Mode de réservation : LibreService ou AvecValidation"),
            ("DelaiAlerteControleTechnique", "30", "Délai en jours avant échéance contrôle technique"),
            ("DelaiAlerteEntretien", "30", "Délai en jours avant échéance entretien"),
            ("DelaiAlerteVidange", "30", "Délai en jours avant échéance vidange"),
            ("DelaiAlerteRevision", "30", "Délai en jours avant échéance révision"),
            ("DelaiAlertePneumatiques", "30", "Délai en jours avant échéance pneumatiques"),
            ("DelaiAlerteAssurance", "30", "Délai en jours avant échéance assurance"),
            ("DureeConservationDonnees", "2555", "Durée de conservation des données en jours (7 ans)"),
            ("DistanceAlerteKm", "5000", "Seuil de distance en km pour alerter"),
            ("NombreSauvegardes", "3", "Nombre minimum de sauvegardes à conserver")
        };
        
        foreach (var (cle, valeur, description) in parameters)
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                INSERT OR IGNORE INTO parametres (Cle, Valeur, Description, DateModification)
                VALUES ($cle, $valeur, $description, $date)";
            cmd.Parameters.AddWithValue("$cle", cle);
            cmd.Parameters.AddWithValue("$valeur", valeur);
            cmd.Parameters.AddWithValue("$description", description);
            cmd.Parameters.AddWithValue("$date", DateTime.UtcNow.ToString("O"));
            cmd.ExecuteNonQuery();
        }
    }

    /// <summary>
    /// Vérifie que la base de données est accessible
    /// </summary>
    public bool HealthCheck()
    {
        try
        {
            using var connection = CreateConnection();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT 1";
            command.ExecuteScalar();
            return Directory.Exists(_dataDirectory);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Exécute une requête SQL paramétrée et retourne le résultat
    /// </summary>
    public async Task<T?> QueryFirstOrDefaultAsync<T>(
        string sql, 
        Func<SqliteDataReader, T> mapper,
        params (string Name, object? Value)[] parameters)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }
        
        await using var reader = await command.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return mapper(reader);
        }
        return default;
    }

    /// <summary>
    /// Exécute une requête SQL paramétrée et retourne une liste
    /// </summary>
    public async Task<List<T>> QueryAsync<T>(
        string sql, 
        Func<SqliteDataReader, T> mapper,
        params (string Name, object? Value)[] parameters)
    {
        var results = new List<T>();
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }
        
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            results.Add(mapper(reader));
        }
        return results;
    }

    /// <summary>
    /// Exécute une commande SQL (INSERT, UPDATE, DELETE)
    /// </summary>
    public async Task<int> ExecuteAsync(
        string sql,
        params (string Name, object? Value)[] parameters)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }
        
        return await command.ExecuteNonQueryAsync();
    }

    /// <summary>
    /// Exécute une commande SQL dans une transaction
    /// </summary>
    public async Task<int> ExecuteInTransactionAsync(
        string sql,
        params (string Name, object? Value)[] parameters)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = connection.BeginTransaction();
        
        try
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = sql;
            
            foreach (var (name, value) in parameters)
            {
                command.Parameters.AddWithValue(name, value ?? DBNull.Value);
            }
            
            var result = await command.ExecuteNonQueryAsync();
            await transaction.CommitAsync();
            return result;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}
