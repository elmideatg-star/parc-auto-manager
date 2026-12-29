# 📖 TUTORIEL D'INSTALLATION COMPLET — POUR DÉBUTANTS
## Parc Auto Manager — de zéro jusqu'au .exe installé

> **Public :** toute personne, même sans aucune connaissance en informatique technique.
> **Objectif :** à la fin de ce tutoriel, vous aurez l'installateur `ParcAutoManager-Setup.exe` prêt à être utilisé sur votre serveur Windows.
> **Temps estimé :** 30 à 45 minutes.

---

## 📋 SOMMAIRE

| Partie | Contenu |
|--------|---------|
| [Partie 1](#partie-1--) | Télécharger et installer Git |
| [Partie 2](#partie-2--) | Télécharger et installer .NET 10 |
| [Partie 3](#partie-3--) | Télécharger et installer Inno Setup |
| [Partie 4](#partie-4--) | Récupérer le projet sur votre PC |
| [Partie 5](#partie-5--) | Vérifier que tout fonctionne |
| [Partie 6](#partie-6--) | Créer le fichier installateur `.exe` |
| [Partie 7](#partie-7--) | Installer l'application sur le serveur |
| [Partie 8](#partie-8--) | Première connexion et compte administrateur |
| [Partie 9](#partie-9--) | Problèmes fréquents et solutions |

---

## Partie 1 — Télécharger et installer Git

**Git** sert à récupérer le code du projet depuis Internet. C'est un outil standard, gratuit et sûr.

### 1.1 Téléchargement

1. Ouvrez votre navigateur (Chrome, Edge, Firefox…).
2. Allez sur le site : **https://git-scm.com/download/win**
3. Le téléchargement commence **automatiquement**. Si ce n'est pas le cas, cliquez sur le lien « Click here to download ».
4. Le fichier `Git-2.x.x-64-bit.exe` est téléchargé dans votre dossier **Téléchargements**.

### 1.2 Installation

1. Ouvrez le dossier **Téléchargements**.
2. **Double-cliquez** sur le fichier `Git-2.x.x-64-bit.exe`.
3. Si Windows affiche une alerte de sécurité, cliquez sur **Exécuter** (ou « Run »).
4. Une fenêtre d'installation s'ouvre. Cliquez sur **Next** (Suivant).
5. **Information License** : cliquez sur **Next**.
6. **Choosing components** : laissez les options par défaut, cliquez sur **Next**.
7. **Choosing the default editor** : laissez **Use Visual Studio Code** (ou l'option proposée), cliquez sur **Next**.
8. **Adjusting your PATH environment** : choisissez **Git from the command line and also from 3rd-party software**, cliquez sur **Next**. *(C'est important pour les étapes suivantes.)*
9. Les autres écrans : cliquez **Next** jusqu'au bout en laissant les valeurs par défaut.
10. À la fin, décochez « View Release Notes » et cliquez sur **Finish**.

✅ **Git est installé.**

---

## Partie 2 — Télécharger et installer .NET 10

**.NET** est le logiciel qui permet à l'application de fonctionner. C'est gratuit.

### 2.1 Téléchargement

1. Allez sur : **https://dotnet.microsoft.com/download**
2. Dans la section **".NET 10"**, cliquez sur le bouton **`SDK`** (pas "Runtime" !).
   - Le SDK contient tout ce qu'il faut pour compiler l'application.
3. Cliquez sur le lien de téléchargement pour **Windows x64**.
4. Le fichier `dotnet-sdk-10.0.xxx-win-x64.exe` est téléchargé.

### 2.2 Installation

1. Ouvrez le dossier **Téléchargements**.
2. **Double-cliquez** sur le fichier `dotnet-sdk-10.0.xxx-win-x64.exe`.
3. Si Windows demande une autorisation, cliquez sur **Oui**.
4. L'assistant d'installation .NET s'ouvre. Cliquez sur **Install**.
5. Patientez pendant l'installation (quelques minutes).
6. À la fin, cliquez sur **Close** (Fermer).

✅ **.NET 10 est installé.**

> **Vérification (facultatif) :** ouvrez PowerShell (clic droit sur le menu Démarrer → "Terminal Windows" ou "Windows PowerShell") et tapez :
> ```
> dotnet --version
> ```
> Vous devez voir un numéro de version commençant par `10.0`.

---

## Partie 3 — Télécharger et installer Inno Setup

**Inno Setup** est l'outil qui créera le fichier installateur `.exe` à partir de l'application.

### 3.1 Téléchargement

1. Allez sur : **https://jrsoftware.org/isinfo.php**
2. Cliquez sur le bouton **Download** (version actuelle, ex: Inno Setup 6.x).
3. Le fichier `innosetup-6.x.x.exe` est téléchargé.

### 3.2 Installation

1. **Double-cliquez** sur le fichier `innosetup-6.x.x.exe`.
2. Cliquez sur **Next**.
3. Acceptez la licence : cochez **I accept the agreement**, cliquez **Next**.
4. Dossier d'installation : laissez par défaut, cliquez **Next**.
5. composants : laissez par défaut, cliquez **Next**.
6. Cliquez **Next** sur les écrans suivants.
7. Cliquez sur **Install**, patientez, puis **Finish**.

✅ **Inno Setup est installé.**

---

## Partie 4 — Récupérer le projet sur votre PC

### 4.1 Ouvrir PowerShell

1. Cliquez sur le **menu Démarrer** de Windows.
2. Tapez : `powershell`
3. Cliquez sur **Windows PowerShell** pour l'ouvrir.

> 💡 Astuce : vous pouvez aussi faire un clic droit sur le menu Démarrer → **Terminal Windows**.

### 4.2 Télécharger le projet

Dans la fenêtre PowerShell qui s'ouvre, tapez **exactement** cette commande (puis appuyez sur Entrée) :

```
git clone https://github.com/elmideatg-star/parc-auto-manager.git
```

Vous verrez des lignes défiler : c'est la récupération du projet. Patientez.

### 4.3 Entrer dans le dossier du projet

Tapez cette commande :

```
cd parc-auto-manager
```

✅ Le projet est maintenant sur votre PC.

---

## Partie 5 — Vérifier que tout fonctionne

Cette étape teste que l'application se lance correctement sur votre PC (mode test).

1. Dans PowerShell (toujours dans le dossier `parc-auto-manager`), tapez :

```
dotnet restore
```

Patientez : cette commande télécharge les composants nécessaires (première fois seulement, quelques minutes).

2. Puis tapez :

```
dotnet run --project ParcAutoManager.Web --urls "http://localhost:8090"
```

3. Une fenêtre PowerShell reste ouverte avec des messages. **Ne fermez pas cette fenêtre.**
4. Ouvrez votre navigateur et allez sur : **http://localhost:8090**
5. Vous devez voir apparaître la page de **connexion** ou la page de **configuration initiale**.

✅ Si la page s'affiche, tout fonctionne !

6. Pour arrêter le test, retournez dans PowerShell et appuyez sur **Ctrl + C**.

---

## Partie 6 — Créer le fichier installateur `.exe`

C'est l'étape qui produit le fichier que vous installerez sur le serveur.

### 6.1 Publier l'application (la compiler pour Windows)

Dans PowerShell, dans le dossier `parc-auto-manager`, tapez :

```
powershell -ExecutionPolicy Bypass -File installer\publish.ps1
```

Patientez quelques minutes : l'application est compilée pour Windows.

À la fin, vous devez voir un message vert : **"Publication réussie !"**

### 6.2 Générer l'installateur avec Inno Setup

1. Ouvrez le **menu Démarrer**.
2. Tapez : `Inno Setup`
3. Cliquez sur **Inno Setup Compiler**.
4. Dans la fenêtre qui s'ouvre, cliquez sur **File** (en haut à gauche) → **Open**.
5. Naviguez jusqu'au dossier du projet, dans le sous-dossier `installer`, et sélectionnez le fichier **`ParcAutoManager.iss`**.
6. Cliquez sur **Open**.
7. Le script s'ouvre dans l'éditeur. **Ne modifiez rien.**
8. Cliquez sur le bouton **Build** (icône avec une flèche verte ▶ en haut de la fenêtre, ou menu **Build** → **Compile**).
9. Patientez : Inno Setup compile l'installateur.

✅ À la fin, un message **"Compilation succeeded"** apparaît.

### 6.3 Retrouver votre installateur

Le fichier **`ParcAutoManager-Setup.exe`** se trouve dans le dossier :
```
parc-auto-manager\output\
```

Copiez ce fichier sur une clé USB ou par email vers le serveur.

---

## Partie 7 — Installer l'application sur le serveur Windows

> À faire sur le **serveur** (Windows Server 2022 ou Windows 10/11), avec un compte **administrateur**.

1. Copiez le fichier `ParcAutoManager-Setup.exe` sur le serveur.
2. **Clic droit** sur le fichier → **Exécuter en tant qu'administrateur**.
3. Si Windows affiche une alerte SmartScreen, cliquez sur **Informations complémentaires** → **Exécuter quand même**.
4. L'assistant d'installation s'ouvre. Cliquez sur **Suivant**.
5. **Dossier d'installation** : laissez `C:\Program Files\Parc Auto Manager`, cliquez **Suivant**.
6. **Port TCP** : laissez **8090** (ou choisissez un autre port libre). Cliquez **Suivant**.
   - L'installateur vérifie que le port est libre.
7. Options supplémentaires : cochez ce que vous souhaitez (icône bureau, règle de pare-feu), cliquez **Suivant**.
8. Cliquez sur **Installer**.
9. Patientez : l'application est installée et le **service Windows** `ParcAutoManager` est créé et démarré.
10. Cliquez sur **Terminer**.

### Vérifier que l'application tourne

Sur le serveur, ouvrez un navigateur et allez sur :
```
http://localhost:8090/sante
```
Vous devez voir le texte **OK**.

Depuis un autre PC du réseau local, allez sur :
```
http://ADRESSE-DU-SERVEUR:8090
```
(remplacez `ADRESSE-DU-SERVEUR` par l'adresse IP du serveur, ex: `192.168.1.50`).

---

## Partie 8 — Première connexion et compte administrateur

1. Ouvrez `http://localhost:8090` **depuis le serveur lui-même** (c'est obligatoire pour la première fois).
2. Vous êtes redirigé vers la page **« Configuration initiale »**.
3. Remplissez le formulaire :
   - **Nom** et **Prénom** : les vôtres.
   - **Email** : votre adresse email.
   - **Mot de passe** : choisissez un mot de passe d'**au moins 10 caractères**.
   - **Confirmer le mot de passe** : retapez-le.
4. Cliquez sur **« Créer le compte administrateur »**.
5. Vous êtes connecté en tant qu'administrateur. 🎉

### Ensuite, créez les comptes des autres utilisateurs

1. Menu **Employés** → **Nouvel employé**.
2. Renseignez nom, prénom, email et rôle (Employé, Responsable ou Administrateur).
3. Un **mot de passe provisoire** s'affiche **une seule fois** : notez-le et communiquez-le à l'employé.
4. À sa première connexion, l'employé devra changer ce mot de passe.

### Ajoutez vos véhicules

Menu **Véhicules** → **Nouveau véhicule** : immatriculation, marque, modèle, année, couleur, kilométrage, photo éventuelle.

---

## Partie 9 — Problèmes fréquents et solutions

| Problème | Solution |
|----------|----------|
| `git` n'est pas reconnu dans PowerShell | Redémarrez PowerShell après l'installation de Git. Vérifiez que l'option "Git from the command line" était cochée pendant l'installation. |
| `dotnet` n'est pas reconnu | Redémarrez PowerShell. Vérifiez avec `dotnet --version`. Réinstallez le .NET SDK si nécessaire. |
| Erreur "Execution of scripts is disabled" avec publish.ps1 | La commande est déjà prévue avec `-ExecutionPolicy Bypass`. Si le problème persiste : `Set-ExecutionPolicy -Scope CurrentUser RemoteSigned` dans PowerShell. |
| La page http://localhost:8090 ne s'ouvre pas | Vérifiez que le service Windows `ParcAutoManager` est démarré (menu Démarrer → "services" → ParcAutoManager → Démarrer). Vérifiez que le port 8090 est libre. |
| `/sante` ne répond pas "OK" | Vérifiez que le dossier `C:\ProgramData\ParcAutoManager` existe et que le compte de service a les droits d'écriture dessus. |
| SmartScreen bloque l'installateur | Clic droit sur le `.exe` → Propriétés → cochez **Débloquer** → OK, puis réessayez. |
| Oubli du mot de passe administrateur | Connectez-vous en localhost, supprimez la base `C:\ProgramData\ParcAutoManager\parcauto.db` en fermant le service, puis refaites la configuration initiale. *(Attention : toutes les données sont perdues.)* |

---

## 📞 En cas de blocage

Relisez la partie correspondante du tutoriel. Les messages d'erreur exacts affichés dans PowerShell ou dans le navigateur sont importants : notez-les.

---

*Guide réalisé pour Parc Auto Manager — version 1.0*
