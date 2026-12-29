# Guide administrateur — Parc Auto Manager

## Installation

1. Exécutez `ParcAutoManager-Setup.exe` en tant qu'administrateur.
2. Choisissez le port TCP (défaut : 8090). L'installateur vérifie qu'il est libre.
3. L'application s'installe dans `C:\Program Files\Parc Auto Manager`.
4. Les données sont stockées dans `C:\ProgramData\ParcAutoManager` (base, photos, sauvegardes).
5. Un service Windows `ParcAutoManager` est créé en démarrage automatique.
6. Ouvrez un navigateur sur `http://localhost:8090` (ou `http://<serveur>:8090` depuis le réseau local).

> **Attention HTTPS** : sans certificat HTTPS, les mots de passe circulent en clair sur le réseau.
> Pour un usage en production, configurez HTTPS avec le certificat de votre établissement.

## Premier accès

À la première connexion depuis le **serveur lui-même (localhost)**, vous êtes redirigé vers la page de
configuration initiale pour créer le compte **administrateur** principal. Cette page n'est accessible
que depuis localhost.

## Gestion des comptes (menu Employés)

- **Créer un employé** : nom, prénom, email, rôle (Employé / Responsable / Administrateur).
  Un **mot de passe provisoire** est généré et affiché **une seule fois** — communiquez-le à l'employé.
  À sa première connexion, l'employé devra changer ce mot de passe obligatoirement.
- **Modifier** : nom, prénom, email, rôle, statut actif.
- **Désactiver/réactiver** : un compte désactivé est déconnecté immédiatement à sa prochaine requête.
- **Réinitialiser le mot de passe** : génère un nouveau mot de passe provisoire.
- Protections : un administrateur ne peut pas se désactiver lui-même ni se retirer son rôle admin.
- Après **5 échecs de connexion**, le compte est bloqué **15 minutes**.

## Gestion des véhicules (menu Véhicules)

- Ajout : immatriculation (unique), marque, modèle, année, couleur, kilométrage, photo (JPG/PNG/WEBP, 5 Mo max).
- Le type de photo est vérifié d'après le **contenu** du fichier, pas seulement l'extension.
- **Désactiver** plutôt que supprimer : un véhicule avec un historique n'est jamais supprimé.
- **Maintenance** : un véhicule en maintenance n'est pas réservable.

## Réservations

- Deux modes (Paramètres) :
  - **Libre-service** : la réservation est validée d'emblée.
  - **Avec validation** : la réservation est « En attente » jusqu'à validation par un responsable.
- **Aucun chevauchement** pour un même véhicule, vérifié dans une transaction atomique.
  Les créneaux contigus (fin = début) sont autorisés.
- Statuts : En attente, Validée, Refusée, Annulée, Terminée.
- L'**historique complet** de chaque réservation est conservé (qui, quand, avant/après).

## Départs et retours

- **Départ** : le kilométrage ne peut pas être inférieur au dernier relevé.
- **Retour** : le kilométrage ne peut pas être inférieur au départ ; la distance est calculée.
- Une distance **> 5 000 km** déclenche une alerte.

## Entretiens et alertes

- Enregistrer les entretiens (vidange, révision, pneumatiques, etc.) avec coût, garage, prochaine échéance.
- **Immobiliser le véhicule** pendant l'entretien : il devient non réservable.
- Alertes automatiques 30 jours avant les échéances (paramétrables).

## Incidents

- Types : dégâts, accident, panne, mécanique, propreté, autre.
- Priorités : Basse, Moyenne, Haute, Critique.
- Statuts : Nouveau → En cours → Résolu.
- Les employés ne voient que **leurs propres** incidents.

## Sauvegardes

- **Automatique quotidienne** (à configurer via le planificateur Windows ou la tâche planifiée).
- **Manuelle** : Paramètres → « Créer une sauvegarde maintenant ».
- Rotation : les **3 dernières sauvegardes** sont conservées dans `C:\ProgramData\ParcAutoManager\backups`.
- **Restauration** : Paramètres → choisir une sauvegarde → « Restaurer ».
  Une sauvegarde préalable est créée automatiquement avant la restauration.
- Procédure de secours en ligne de commande : voir README technique.

## RGPD

- **Conservation** : durée réglable (défaut 7 ans).
- **Purge** : Paramètres → purger les données au-delà de la durée de conservation.
- **Export des données d'un employé** : Paramètres → export RGPD (fichier texte avec ses réservations et incidents).
- Les motifs de réservation ne doivent contenir **aucune donnée de santé**.

## Journaux

Toutes les opérations sensibles (connexions, créations, modifications, suppressions) sont journalisées
dans la table `journal_operations`.

## Dépannage

- **L'application ne démarre pas** : vérifier que le port 8090 est libre, consulter
  `C:\ProgramData\ParcAutoManager` (droits d'écriture).
- **Endpoint de santé** : `http://localhost:8090/sante` doit répondre `OK`.
- **Compte bloqué** : attendre 15 minutes ou réinitialiser le mot de passe.
- **Retour arrière (mise à jour)** : la désinstallation propose de conserver ou non les données
  (`C:\ProgramData\ParcAutoManager` n'est pas supprimé par défaut).
