# Parc Auto Manager — README technique

Logiciel de gestion de parc automobile. Application web ASP.NET Core MVC avec base SQLite, déployée comme service Windows.

## Technologies

- **.NET 10 LTS** — framework
- **ASP.NET Core MVC** — pattern MVC
- **SQLite** — base de données embarquée (fichier `parcauto.db`)
- **Microsoft.Data.Sqlite** — provider ADO.NET avec requêtes paramétrées
- **Bootstrap 5** — interface responsive (fichiers locaux, pas de CDN)
- **PBKDF2 (SHA256, 100 000 iterations)** — hachage des mots de passe

## Architecture

```
ParcAutoManager/
├── CONTEXTE.md                  # Règles projet
├── ParcAutoManager.slnx         # Solution
├── ParcAutoManager.Web/         # Application web
│   ├── Controllers/             # Auth, Employes, Vehicules, Reservations,
│   │                            # Planning, Entretiens, Incidents, Home, Parametres
│   ├── Models/                  # Entités + ViewModels
│   ├── Services/                # Database, Auth, Employee, Vehicule,
│   │                            # Reservation, Planning, EntretienIncident,
│   │                            # Statistiques, Parametre
│   ├── Middleware/              # AuthorizationMiddleware (revérification à chaque requête)
│   ├── Views/                   # Vues Razor par contrôleur
│   ├── Program.cs               # Configuration DI, auth cookie, session, sécurité
│   └── appsettings.json         # Configuration (DataDirectory)
├── installer/                   # Scripts d'installation Windows
│   ├── ParcAutoManager.iss      # Script Inno Setup
│   ├── install-service.bat      # Installation du service Windows
│   ├── remove-service.bat       # Désinstallation du service
│   └── publish.ps1              # Publication self-contained win-x64
└── docs/                        # Documentation
```

## Configuration

Le dossier de données est configurable via `DataDirectory` dans `appsettings.json`.
Par défaut (production Windows) : `C:\ProgramData\ParcAutoManager`.
Le dossier de données **ne doit jamais être dans le dossier du programme** (vérifié au démarrage).

## Base de données

Tables : `utilisateurs`, `vehicules`, `reservations`, `suivi_reservations`,
`entretiens`, `incidents`, `fichiers`, `journal_operations`, `parametres`.

Toutes les requêtes sont **paramétrées**. Les réservations utilisent une
**transaction sérialisable** pour la détection de conflits (10 demandes
simultanées → une seule acceptée).

## Sécurité

- Cookies d'authentification HttpOnly, SameSite=Strict, expiration 8h glissante
- CSRF (AntiForgeryToken) sur tous les formulaires POST
- En-têtes : X-Content-Type-Options, X-Frame-Options, X-XSS-Protection, Referrer-Policy
- Blocage de compte 15 min après 5 échecs de connexion
- Premier administrateur créé uniquement depuis localhost
- Changement obligatoire du mot de passe provisoire
- Revérification du compte actif à **chaque requête** (désactivation immédiate)
- Pièces jointes : type vérifié par le **contenu** (magic bytes), stockées hors du site
- Journal des opérations sensibles

## Compilation et publication

```bash
# Restaurer (source NuGet locale ou nuget.org)
dotnet restore --source /chemin/vers/packages

# Compiler
dotnet build -c Release

# Publier en autonome pour Windows (sur Windows ou avec le RID win-x64)
dotnet publish -c Release -r win-x64 --self-contained true -o ./publish
```

## Installation Windows

1. Publier l'application (script `installer/publish.ps1`)
2. Compiler `installer/ParcAutoManager.iss` avec Inno Setup 6 → `ParcAutoManager-Setup.exe`
3. Exécuter l'installateur (droits admin)
4. L'application s'installe en service Windows `ParcAutoManager` (démarrage auto)
5. Accéder à `http://localhost:8090` (port configurable pendant l'installation)

## Mode portable (test)

```bash
dotnet run --project ParcAutoManager.Web --urls "http://localhost:8090"
```

Le dossier de données par défaut en développement : `%TEMP%\ParcAutoManager`.

## Endpoint de santé

`GET /sante` → répond `OK` si la base de données et le dossier de données sont accessibles.
