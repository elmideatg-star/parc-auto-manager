using Microsoft.Data.Sqlite;
using ParcAutoManager.Web.Models;

namespace ParcAutoManager.Web.Services;

/// <summary>
/// Service de gestion des réservations avec détection de conflits en transaction
/// </summary>
public class ReservationService
{
    private readonly DatabaseService _db;
    private readonly ILogger<ReservationService> _logger;

    public ReservationService(DatabaseService db, ILogger<ReservationService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<List<ReservationListItem>> GetAllReservationsAsync()
    {
        return await _db.QueryAsync(
            @"SELECT r.Id, v.Immatriculation || ' - ' || v.Marque || ' ' || v.Modele as Vehicule,
                     u.Prenom || ' ' || u.Nom as Employe,
                     r.DateDebut, r.DateFin, r.Statut, r.Motif
              FROM reservations r
              JOIN vehicules v ON r.VehiculeId = v.Id
              JOIN utilisateurs u ON r.EmployeId = u.Id
              ORDER BY r.DateDebut DESC",
            reader => new ReservationListItem
            {
                Id = reader.GetInt32(0),
                Vehicule = reader.GetString(1),
                Employe = reader.GetString(2),
                DateDebut = DateTime.Parse(reader.GetString(3)),
                DateFin = DateTime.Parse(reader.GetString(4)),
                Statut = reader.GetString(5),
                Motif = reader.GetString(6)
            }
        );
    }

    public async Task<List<ReservationListItem>> GetMyReservationsAsync(int employeeId)
    {
        return await _db.QueryAsync(
            @"SELECT r.Id, v.Immatriculation || ' - ' || v.Marque || ' ' || v.Modele as Vehicule,
                     u.Prenom || ' ' || u.Nom as Employe,
                     r.DateDebut, r.DateFin, r.Statut, r.Motif
              FROM reservations r
              JOIN vehicules v ON r.VehiculeId = v.Id
              JOIN utilisateurs u ON r.EmployeId = u.Id
              WHERE r.EmployeId = $empId
              ORDER BY r.DateDebut DESC",
            reader => new ReservationListItem
            {
                Id = reader.GetInt32(0),
                Vehicule = reader.GetString(1),
                Employe = reader.GetString(2),
                DateDebut = DateTime.Parse(reader.GetString(3)),
                DateFin = DateTime.Parse(reader.GetString(4)),
                Statut = reader.GetString(5),
                Motif = reader.GetString(6)
            },
            ("$empId", employeeId)
        );
    }

    public async Task<Reservation?> GetReservationByIdAsync(int id)
    {
        return await _db.QueryFirstOrDefaultAsync(
            "SELECT * FROM reservations WHERE Id = $id",
            MapReservation,
            ("$id", id)
        );
    }

    public async Task<List<Vehicule>> GetAvailableVehiculesAsync(DateTime debut, DateTime fin)
    {
        return await _db.QueryAsync(
            @"SELECT * FROM vehicules v
              WHERE v.Actif = 1 AND v.EnMaintenance = 0
              AND NOT EXISTS (
                  SELECT 1 FROM reservations r
                  WHERE r.VehiculeId = v.Id
                  AND r.Statut IN ('EnAttente', 'Validee')
                  AND r.DateDebut < $fin AND r.DateFin > $debut
              )
              ORDER BY v.Marque, v.Modele",
            MapVehicule,
            ("$debut", debut.ToString("O")),
            ("$fin", fin.ToString("O"))
        );
    }

    /// <summary>
    /// Crée une réservation avec détection de conflit dans UNE SEULE transaction.
    /// Dix demandes simultanées → une seule acceptée.
    /// </summary>
    public async Task<(Reservation? Reservation, string? Error)> CreateReservationAsync(
        ReservationCreateViewModel model, int createdById, bool autoValidate)
    {
        // Valider les dates
        if (model.DateFin <= model.DateDebut)
            return (null, "La date de fin doit être après la date de début.");

        if (model.DateDebut < DateTime.Now.AddMinutes(-5))
            return (null, "La date de début ne peut pas être dans le passé.");

        await using var connection = new SqliteConnection(_db.GetConnectionString());
        await connection.OpenAsync();
        // Transaction IMMÉDIATE pour verrouiller l'écriture
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable);

        try
        {
            // Vérifier que le véhicule existe et est réservable
            var vehicule = await GetVehiculeInTransactionAsync(connection, transaction, model.VehiculeId);
            if (vehicule == null)
                return (null, "Véhicule introuvable.");
            if (!vehicule.Actif || vehicule.EnMaintenance)
                return (null, "Ce véhicule n'est pas réservable (maintenance ou désactivé).");

            // VÉRIFICATION DE CONFLIT dans la transaction
            var hasConflict = await CheckConflictInTransactionAsync(
                connection, transaction, model.VehiculeId, model.DateDebut, model.DateFin, null);
            if (hasConflict)
                return (null, "Ce véhicule est déjà réservé sur ce créneau.");

            // Déterminer le statut initial
            var parametre = await GetParametreAsync(connection, transaction, "ModeReservation");
            var statut = autoValidate && parametre == "LibreService" ? "Validee" : "EnAttente";
            if (parametre == "LibreService") statut = "Validee";

            var dateCreation = DateTime.UtcNow.ToString("O");
            var dateValidation = statut == "Validee" ? dateCreation : null;

            // Insérer la réservation
            await using var insertCmd = connection.CreateCommand();
            insertCmd.Transaction = transaction;
            insertCmd.CommandText = @"
                INSERT INTO reservations (VehiculeId, EmployeId, DateDebut, DateFin, Motif, Destination, Commentaire, Statut, DateCreation, CreeParId, DateValidation, ValideParId)
                VALUES ($vehId, $empId, $debut, $fin, $motif, $dest, $comment, $statut, $date, $creePar, $dateVal, $validePar);
                SELECT last_insert_rowid();";
            insertCmd.Parameters.AddWithValue("$vehId", model.VehiculeId);
            insertCmd.Parameters.AddWithValue("$empId", model.EmployeId);
            insertCmd.Parameters.AddWithValue("$debut", model.DateDebut.ToString("O"));
            insertCmd.Parameters.AddWithValue("$fin", model.DateFin.ToString("O"));
            insertCmd.Parameters.AddWithValue("$motif", model.Motif);
            insertCmd.Parameters.AddWithValue("$dest", (object?)model.Destination ?? DBNull.Value);
            insertCmd.Parameters.AddWithValue("$comment", (object?)model.Commentaire ?? DBNull.Value);
            insertCmd.Parameters.AddWithValue("$statut", statut);
            insertCmd.Parameters.AddWithValue("$date", dateCreation);
            insertCmd.Parameters.AddWithValue("$creePar", createdById);
            insertCmd.Parameters.AddWithValue("$dateVal", (object?)dateValidation ?? DBNull.Value);
            insertCmd.Parameters.AddWithValue("$validePar", statut == "Validee" ? createdById : DBNull.Value);

            var reservationId = Convert.ToInt32(await insertCmd.ExecuteScalarAsync());

            // Enregistrer dans l'historique (suivi)
            await InsertSuiviAsync(connection, transaction, reservationId, createdById,
                "Creation", null, $"Statut: {statut}");

            await transaction.CommitAsync();

            var reservation = await GetReservationByIdAsync(reservationId);
            return (reservation, null);
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 5 || ex.SqliteErrorCode == 6) // SQLITE_BUSY
        {
            await transaction.RollbackAsync();
            _logger.LogWarning("Conflit de verrou SQLite détecté");
            return (null, "Conflit de réservation détecté. Veuillez réessayer.");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<(bool Success, string? Error)> UpdateReservationAsync(
        ReservationEditViewModel model, int modifiedById)
    {
        if (model.DateFin <= model.DateDebut)
            return (false, "La date de fin doit être après la date de début.");

        var existing = await GetReservationByIdAsync(model.Id);
        if (existing == null)
            return (false, "Réservation introuvable.");

        // Sauvegarder l'état avant pour l'historique
        var avant = $"Vehicule:{existing.VehiculeId}, Employe:{existing.EmployeId}, Debut:{existing.DateDebut:O}, Fin:{existing.DateFin:O}, Statut:{existing.Statut}";

        await using var connection = new SqliteConnection(_db.GetConnectionString());
        await connection.OpenAsync();
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable);

        try
        {
            // Vérifier les conflits (en excluant cette réservation)
            var hasConflict = await CheckConflictInTransactionAsync(
                connection, transaction, model.VehiculeId, model.DateDebut, model.DateFin, model.Id);
            if (hasConflict)
                return (false, "Ce véhicule est déjà réservé sur ce créneau.");

            var apres = $"Vehicule:{model.VehiculeId}, Employe:{model.EmployeId}, Debut:{model.DateDebut:O}, Fin:{model.DateFin:O}, Statut:{model.Statut}";

            await using var cmd = connection.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = @"
                UPDATE reservations
                SET VehiculeId=$vehId, EmployeId=$empId, DateDebut=$debut, DateFin=$fin,
                    Motif=$motif, Destination=$dest, Commentaire=$comment, Statut=$statut
                WHERE Id=$id";
            cmd.Parameters.AddWithValue("$vehId", model.VehiculeId);
            cmd.Parameters.AddWithValue("$empId", model.EmployeId);
            cmd.Parameters.AddWithValue("$debut", model.DateDebut.ToString("O"));
            cmd.Parameters.AddWithValue("$fin", model.DateFin.ToString("O"));
            cmd.Parameters.AddWithValue("$motif", model.Motif);
            cmd.Parameters.AddWithValue("$dest", (object?)model.Destination ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$comment", (object?)model.Commentaire ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$statut", model.Statut);
            cmd.Parameters.AddWithValue("$id", model.Id);
            await cmd.ExecuteNonQueryAsync();

            await InsertSuiviAsync(connection, transaction, model.Id, modifiedById, "Modification", avant, apres);

            await transaction.CommitAsync();
            return (true, null);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<(bool Success, string? Error)> ValidateReservationAsync(int reservationId, int validatedById)
    {
        var reservation = await GetReservationByIdAsync(reservationId);
        if (reservation == null) return (false, "Réservation introuvable.");
        if (reservation.Statut != "EnAttente") return (false, "Seules les réservations en attente peuvent être validées.");

        // Revérifier les conflits au moment de la validation
        var hasConflict = await CheckConflictAsync(reservation.VehiculeId, reservation.DateDebut, reservation.DateFin, reservationId);
        if (hasConflict) return (false, "Conflit détecté : le véhicule est déjà réservé sur ce créneau.");

        await _db.ExecuteAsync(@"
            UPDATE reservations SET Statut='Validee', DateValidation=$date, ValideParId=$validePar WHERE Id=$id",
            ("$date", DateTime.UtcNow.ToString("O")),
            ("$validePar", validatedById),
            ("$id", reservationId)
        );

        await AddSuiviAsync(reservationId, validatedById, "Validation", "EnAttente", "Validee");
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> RefuseReservationAsync(int reservationId, int refusedById, string motifRefus)
    {
        var reservation = await GetReservationByIdAsync(reservationId);
        if (reservation == null) return (false, "Réservation introuvable.");
        if (reservation.Statut != "EnAttente") return (false, "Seules les réservations en attente peuvent être refusées.");

        await _db.ExecuteAsync(
            "UPDATE reservations SET Statut='Refusee' WHERE Id=$id",
            ("$id", reservationId)
        );

        await AddSuiviAsync(reservationId, refusedById, "Refus", "EnAttente", $"Refusee - Motif: {motifRefus}");
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> CancelReservationAsync(int reservationId, int cancelledById)
    {
        var reservation = await GetReservationByIdAsync(reservationId);
        if (reservation == null) return (false, "Réservation introuvable.");
        if (reservation.Statut == "Terminee" || reservation.Statut == "Annulee")
            return (false, "Cette réservation ne peut plus être annulée.");

        await _db.ExecuteAsync(
            "UPDATE reservations SET Statut='Annulee' WHERE Id=$id",
            ("$id", reservationId)
        );

        await AddSuiviAsync(reservationId, cancelledById, "Annulation", reservation.Statut, "Annulee");
        return (true, null);
    }

    public async Task<ReservationDetailsViewModel> GetReservationDetailsAsync(int id)
    {
        var reservation = await GetReservationByIdAsync(id);
        if (reservation == null) return new ReservationDetailsViewModel();

        var vehicule = await _db.QueryFirstOrDefaultAsync(
            "SELECT * FROM vehicules WHERE Id=$id", MapVehicule, ("$id", reservation.VehiculeId));
        var employe = await _db.QueryFirstOrDefaultAsync(
            "SELECT * FROM utilisateurs WHERE Id=$id", MapUtilisateur, ("$id", reservation.EmployeId));
        var creePar = reservation.CreeParId.HasValue
            ? await _db.QueryFirstOrDefaultAsync("SELECT * FROM utilisateurs WHERE Id=$id", MapUtilisateur, ("$id", reservation.CreeParId.Value))
            : null;
        var validePar = reservation.ValideParId.HasValue
            ? await _db.QueryFirstOrDefaultAsync("SELECT * FROM utilisateurs WHERE Id=$id", MapUtilisateur, ("$id", reservation.ValideParId.Value))
            : null;

        var historique = await _db.QueryAsync(
            @"SELECT s.*, u.Prenom || ' ' || u.Nom as Utilisateur
              FROM suivi_reservations s
              JOIN utilisateurs u ON s.UtilisateurId = u.Id
              WHERE s.ReservationId=$id ORDER BY s.DateModification DESC",
            reader => new SuiviReservation
            {
                Id = reader.GetInt32(0),
                ReservationId = reader.GetInt32(1),
                UtilisateurId = reader.GetInt32(2),
                DateModification = DateTime.Parse(reader.GetString(3)),
                Action = reader.GetString(4),
                Avant = reader.IsDBNull(5) ? null : reader.GetString(5),
                Apres = reader.IsDBNull(6) ? null : reader.GetString(6)
            },
            ("$id", id)
        );

        return new ReservationDetailsViewModel
        {
            Reservation = reservation,
            Vehicule = vehicule,
            Employe = employe,
            CreePar = creePar,
            ValidePar = validePar,
            Historique = historique
        };
    }

    // === DÉPART / RETOUR ===

    public async Task<(bool Success, string? Error, int Distance)> RecordDepartureAsync(
        int reservationId, int kilometrage, DateTime date, string? etat, string? observations, int recordedById)
    {
        var reservation = await GetReservationByIdAsync(reservationId);
        if (reservation == null) return (false, "Réservation introuvable.", 0);
        if (reservation.Statut != "Validee") return (false, "Seules les réservations validées peuvent faire l'objet d'un départ.", 0);

        var vehicule = await _db.QueryFirstOrDefaultAsync(
            "SELECT * FROM vehicules WHERE Id=$id", MapVehicule, ("$id", reservation.VehiculeId));
        if (vehicule == null) return (false, "Véhicule introuvable.", 0);

        if (kilometrage < vehicule.KilometrageActuel)
            return (false, $"Le kilométrage ({kilometrage}) ne peut pas être inférieur au dernier relevé ({vehicule.KilometrageActuel}).", 0);

        await _db.ExecuteAsync(
            "UPDATE vehicules SET KilometrageActuel=$km WHERE Id=$id",
            ("$km", kilometrage),
            ("$id", reservation.VehiculeId)
        );

        await AddSuiviAsync(reservationId, recordedById, "Depart",
            $"Km:{vehicule.KilometrageActuel}", $"Km:{kilometrage}, Etat:{etat}, Obs:{observations}");

        return (true, null, kilometrage - vehicule.KilometrageActuel);
    }

    public async Task<(bool Success, string? Error, int Distance)> RecordReturnAsync(
        int reservationId, int kilometrage, DateTime date, string? etat, string? observations, int recordedById)
    {
        var reservation = await GetReservationByIdAsync(reservationId);
        if (reservation == null) return (false, "Réservation introuvable.", 0);
        if (reservation.Statut != "Validee") return (false, "Réservation non valide.", 0);

        var vehicule = await _db.QueryFirstOrDefaultAsync(
            "SELECT * FROM vehicules WHERE Id=$id", MapVehicule, ("$id", reservation.VehiculeId));
        if (vehicule == null) return (false, "Véhicule introuvable.", 0);

        // Récupérer le kilométrage de départ (dernier relevé)
        var kmDepart = vehicule.KilometrageActuel;

        if (kilometrage < kmDepart)
            return (false, $"Le kilométrage au retour ({kilometrage}) ne peut pas être inférieur au départ ({kmDepart}).", 0);

        var distance = kilometrage - kmDepart;

        await _db.ExecuteAsync(
            "UPDATE vehicules SET KilometrageActuel=$km WHERE Id=$id",
            ("$km", kilometrage),
            ("$id", reservation.VehiculeId)
        );

        await _db.ExecuteAsync(
            "UPDATE reservations SET Statut='Terminee' WHERE Id=$id",
            ("$id", reservationId)
        );

        var alerte = distance > 5000 ? $" ALERTE: distance de {distance} km > 5000 km !" : "";
        await AddSuiviAsync(reservationId, recordedById, "Retour",
            $"Km:{kmDepart}", $"Km:{kilometrage}, Distance:{distance} km, Etat:{etat}{alerte}");

        return (true, alerte.Length > 0 ? $"Distance de {distance} km — dépassement du seuil de 5000 km !" : null, distance);
    }

    // === PRIVÉS ===

    private async Task<bool> CheckConflictAsync(int vehiculeId, DateTime debut, DateTime fin, int? excludeReservationId)
    {
        var excludeSql = excludeReservationId.HasValue ? "AND Id != $excludeId" : "";
        var result = await _db.QueryFirstOrDefaultAsync(
            $@"SELECT COUNT(*) FROM reservations
               WHERE VehiculeId=$vehId AND Statut IN ('EnAttente','Validee')
               AND DateDebut < $fin AND DateFin > $debut {excludeSql}
               LIMIT 1",
            reader => reader.GetInt32(0),
            ("$vehId", vehiculeId),
            ("$debut", debut.ToString("O")),
            ("$fin", fin.ToString("O")),
            ("$excludeId", excludeReservationId)
        );
        return result > 0;
    }

    private async Task<bool> CheckConflictInTransactionAsync(
        SqliteConnection connection, SqliteTransaction transaction,
        int vehiculeId, DateTime debut, DateTime fin, int? excludeReservationId)
    {
        var excludeSql = excludeReservationId.HasValue ? "AND Id != $excludeId" : "";
        await using var cmd = connection.CreateCommand();
        cmd.Transaction = transaction;
        cmd.CommandText = $@"SELECT COUNT(*) FROM reservations
               WHERE VehiculeId=$vehId AND Statut IN ('EnAttente','Validee')
               AND DateDebut < $fin AND DateFin > $debut {excludeSql}
               LIMIT 1";
        cmd.Parameters.AddWithValue("$vehId", vehiculeId);
        cmd.Parameters.AddWithValue("$debut", debut.ToString("O"));
        cmd.Parameters.AddWithValue("$fin", fin.ToString("O"));
        if (excludeReservationId.HasValue)
            cmd.Parameters.AddWithValue("$excludeId", excludeReservationId.Value);
        var count = Convert.ToInt32(await cmd.ExecuteScalarAsync());
        return count > 0;
    }

    private async Task<Vehicule?> GetVehiculeInTransactionAsync(
        SqliteConnection connection, SqliteTransaction transaction, int id)
    {
        await using var cmd = connection.CreateCommand();
        cmd.Transaction = transaction;
        cmd.CommandText = "SELECT * FROM vehicules WHERE Id=$id";
        cmd.Parameters.AddWithValue("$id", id);
        await using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
            return MapVehicule(reader);
        return null;
    }

    private async Task<string> GetParametreAsync(SqliteConnection connection, SqliteTransaction transaction, string cle)
    {
        await using var cmd = connection.CreateCommand();
        cmd.Transaction = transaction;
        cmd.CommandText = "SELECT Valeur FROM parametres WHERE Cle=$cle";
        cmd.Parameters.AddWithValue("$cle", cle);
        var result = await cmd.ExecuteScalarAsync();
        return result?.ToString() ?? "AvecValidation";
    }

    private async Task InsertSuiviAsync(
        SqliteConnection connection, SqliteTransaction transaction,
        int reservationId, int userId, string action, string? avant, string? apres)
    {
        await using var cmd = connection.CreateCommand();
        cmd.Transaction = transaction;
        cmd.CommandText = @"
            INSERT INTO suivi_reservations (ReservationId, UtilisateurId, DateModification, Action, Avant, Apres)
            VALUES ($resId, $userId, $date, $action, $avant, $apres)";
        cmd.Parameters.AddWithValue("$resId", reservationId);
        cmd.Parameters.AddWithValue("$userId", userId);
        cmd.Parameters.AddWithValue("$date", DateTime.UtcNow.ToString("O"));
        cmd.Parameters.AddWithValue("$action", action);
        cmd.Parameters.AddWithValue("$avant", (object?)avant ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$apres", (object?)apres ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task AddSuiviAsync(int reservationId, int userId, string action, string? avant, string? apres)
    {
        await _db.ExecuteAsync(@"
            INSERT INTO suivi_reservations (ReservationId, UtilisateurId, DateModification, Action, Avant, Apres)
            VALUES ($resId, $userId, $date, $action, $avant, $apres)",
            ("$resId", reservationId),
            ("$userId", userId),
            ("$date", DateTime.UtcNow.ToString("O")),
            ("$action", action),
            ("$avant", avant),
            ("$apres", apres)
        );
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
