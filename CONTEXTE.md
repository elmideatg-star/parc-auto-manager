# Projet : PARC AUTO MANAGER

Logiciel de gestion de parc automobile, **entièrement en français**, fonctionnel (pas une maquette), fourni sous forme d'un **installateur Windows `.exe`**.

## Règles de travail
- Une tâche à la fois. Fichiers **complets** (jamais « le reste est inchangé »).
- À chaque tâche : écris le code, compile, lance les tests, corrige. N'écris « terminé » que si la compilation et les tests passent. Sinon dis exactement ce qui n'a pas pu être vérifié.
- N'invente aucune fonctionnalité déjà « finie ». Ne supprime aucun fichier existant sans prévenir.
- L'utilisateur n'est pas développeur : explique en phrases simples, donne les commandes exactes à taper.

## Technologies imposées
- .NET 10 LTS, ASP.NET Core MVC, C#, SQLite (aucun serveur SQL), Bootstrap 5, JavaScript.
- Aucune ressource externe à l'exécution (pas de CDN) : l'application fonctionne sans Internet.
- Requêtes SQL **paramétrées** uniquement.
- Données (base, photos, sauvegardes) **hors** du dossier du programme : `C:\ProgramData\ParcAutoManager`.

## Cible
- Windows Server 2022 (et Windows 10/11 pour les tests). Ne pas modifier IIS ni Windows Internal Database.
- 10 à 20 véhicules, 10 à 30 employés, plusieurs utilisateurs simultanés, réseau local.

## Profils
- **Administrateur** : tout (comptes, véhicules, réservations, entretiens, incidents, historiques, statistiques, paramètres).
- **Responsable** : plannings, véhicules, entretiens, incidents, valider/refuser les réservations, historiques, statistiques, exports.
- **Employé** : voir les véhicules disponibles et le planning, réserver pour lui seul, voir ses réservations, déclarer kilomètres et incidents, voir son historique. Ne voit jamais les motifs, photos ni incidents des autres.
- Les droits sont vérifiés **côté serveur à chaque requête**.

## Modules
Tableau de bord, Planning mensuel (vues Jour, Semaine, Mois ; par véhicule ou par employé), Planning annuel, Réservations, Véhicules, Employés, Entretiens, Incidents, Historiques, Statistiques, Paramètres. Menu latéral adapté au profil.

## Règles métier essentielles
- Réservation : véhicule, employé, départ, retour, motif, destination facultative, commentaire. Statuts : En attente, Validée, Refusée, Annulée, Terminée.
- Deux modes (réglable) : libre-service (validée d'emblée) ou avec validation par un responsable.
- **Aucun chevauchement** pour un même véhicule, vérifié et enregistré dans **une seule transaction** (dix demandes simultanées → une seule acceptée). Créneaux contigus autorisés.
- Véhicule immobilisé en maintenance ou désactivé : non réservable. Un véhicule avec historique n'est jamais supprimé, seulement désactivé.
- Départ : kilométrage jamais inférieur au dernier relevé. Retour : jamais inférieur au départ, distance calculée, distance > 5 000 km signalée.
- Historique de toutes les modifications d'une réservation (qui, quand, avant/après).
- Alertes : contrôle technique, prochain entretien, vidange, révision, pneumatiques, assurance, autres échéances paramétrables.
- Incidents : dégâts, accident, panne, mécanique, propreté, autre ; priorité ; statut Nouveau / En cours / Résolu.

## Sécurité
- Mots de passe hachés (PBKDF2), 10 caractères minimum, changement obligatoire du mot de passe provisoire, blocage 15 min après 5 échecs.
- Premier administrateur créé uniquement depuis le serveur (localhost).
- Jeton CSRF sur tous les formulaires, validation des saisies, protection contre l'injection HTML, en-têtes de sécurité, sessions expirantes, désactivation de compte immédiate.
- Pièces jointes (JPG, PNG, WEBP, PDF, 5 Mo) : type vérifié d'après le **contenu**, stockées hors du site, servies après contrôle des droits.
- Journal des opérations sensibles. RGPD : durée de conservation réglable, purge, export des données d'un employé, aucune donnée de santé dans les motifs.
- HTTPS possible (certificat de l'établissement) ; avertir que sans HTTPS les mots de passe circulent en clair.

## Exports et sauvegardes
- Export Excel (.xlsx réel, sans formules injectables) et PDF, réservés administrateur et responsable.
- Sauvegarde automatique quotidienne (base + pièces jointes), rotation (3 minimum conservées), sauvegarde manuelle, restauration depuis l'interface (avec sauvegarde préalable) et procédure de secours en ligne de commande.

## Livrable
`ParcAutoManager-Setup.exe` : application **autonome** (self-contained win-x64, rien d'autre à installer), service Windows `ParcAutoManager` en démarrage automatique, port 8090 réglable (vérifié libre), règle de pare-feu facultative, mise à jour qui conserve les données, désinstallation propre. Mode portable pour tester sur un portable. Guides : administrateur, employé, README technique.

## Interface
Fond clair, bleu foncé principal, gris clair, vert = disponible/validée, orange = en attente, rouge = indisponible/incident/maintenance, navigation latérale, responsive, simple pour des employés peu à l'aise.
