# Guide de sauvegarde et restauration

## Sauvegarder depuis l'application

1. Ouvrez l'écran **Paramètres** dans le menu latéral.
2. Dans la carte **Sauvegarde**, cliquez sur **Sauvegarder la base**.
3. Choisissez un emplacement et un nom de fichier (un nom est proposé automatiquement avec la date et l'heure).
4. Attendez la fin de l'opération. Une notification de succès ou d'erreur s'affiche.

## Où conserver les fichiers `.backup`

> **Ne conservez jamais les sauvegardes uniquement sur le PC du pressing.**

Copiez chaque fichier `.backup` sur un support externe :

- **Clé USB** ou disque dur externe
- **Service de stockage en ligne** (Google Drive, OneDrive, etc.)
- **Un autre ordinateur** du réseau

Conservez au moins les 3 dernières sauvegardes.

## Si pg_dump est introuvable

L'application cherche `pg_dump.exe` dans `C:\Program Files\PostgreSQL\<version>\bin`. Si PostgreSQL n'est pas installé sur ce poste (par exemple un poste distant qui se connecte via Tailscale), vous pouvez :

- Installer les **outils en ligne de commande PostgreSQL** sur ce poste.
- Ou effectuer la sauvegarde **depuis le PC hôte** (celui qui héberge PostgreSQL).

## Restaurer une sauvegarde

> **Fermez l'application Laundrypress sur tous les postes avant de restaurer.**

Ouvrez un terminal (PowerShell ou Invite de commandes) **sur le PC hôte** et exécutez :

```powershell
& "C:\Program Files\PostgreSQL\16\bin\pg_restore.exe" -U laundrypress_user -h localhost -d laundrypress_db --clean --if-exists "C:\chemin\vers\le\fichier.backup"
```

Remplacez :

- `16` par votre version de PostgreSQL (vérifiez dans `C:\Program Files\PostgreSQL\`).
- Le chemin du fichier `.backup` par le chemin réel de votre sauvegarde.

Le mot de passe de l'utilisateur `laundrypress_user` sera demandé.

### Options de pg_restore

| Option | Rôle |
|---|---|
| `--clean` | Supprime les objets existants avant de les recréer |
| `--if-exists` | Évite les erreurs si un objet n'existe pas encore |
| `-U` | Utilisateur PostgreSQL |
| `-h` | Adresse du serveur (localhost si local) |
| `-d` | Nom de la base de données |

## En cas de problème

- Vérifiez que PostgreSQL est bien démarré (service `postgresql-x64-16`).
- Vérifiez que le fichier `.backup` n'est pas vide (taille > 0).
- Consultez le journal de l'application dans le dossier `logs/` à côté de l'exécutable.
