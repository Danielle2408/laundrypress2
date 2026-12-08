# Guide réseau — Partager la base Laundrypress entre plusieurs PC

Ce guide explique comment relier plusieurs postes (caisse, réception, atelier) à une **seule base PostgreSQL 16**, via un réseau privé **Tailscale**.

---

## 1. Préparer le PC hôte (celui qui héberge PostgreSQL)

### 1.1 Autoriser les connexions entrantes dans PostgreSQL

1. Ouvrez le fichier `postgresql.conf` (généralement dans `C:\Program Files\PostgreSQL\16\data\postgresql.conf`) et modifiez la ligne :
   ```conf
   listen_addresses = '*'
   ```
2. Ouvrez le fichier `pg_hba.conf` (dans le même dossier) et ajoutez la règle suivante pour n'accepter que les postes de votre réseau Tailscale :
   ```conf
   host laundrypress_db laundrypress_user 100.64.0.0/10 scram-sha-256
   ```
3. Redémarrez le service Windows **`postgresql-x64-16`** (via `services.msc` ou en PowerShell administrateur) :
   ```powershell
   Restart-Service postgresql-x64-16
   ```

### 1.2 Ouvrir le pare-feu Windows uniquement pour Tailscale

Exécutez PowerShell **en tant qu'administrateur** sur le PC hôte :

```powershell
New-NetFirewallRule -DisplayName "PostgreSQL Laundrypress" -Direction Inbound -Protocol TCP -LocalPort 5432 -Action Allow -RemoteAddress 100.64.0.0/10
```

> [!CAUTION]
> **Sécurité :** N'exposez **jamais** le port TCP `5432` sur Internet (ne faites pas de redirection de port sur votre box/routeur et n'utilisez pas `0.0.0.0/0` dans `pg_hba.conf`). Limitez toujours l'accès à la plage privée Tailscale `100.64.0.0/10`.

---

## 2. Configurer les autres PC (postes clients)

1. Installez et connectez **Tailscale** avec le même compte sur chaque poste.
2. Sur le PC hôte, ouvrez **« Configurer le serveur »** (ou **« Afficher mon adresse »**) et notez l'adresse étiquetée **Tailscale** (`100.x.y.z`).
3. Sur chaque autre PC, lancez Laundrypress, ouvrez **« Configurer le serveur »**, saisissez l'adresse Tailscale (`100.x.y.z`) de l'hôte dans le champ **Hôte**, testez la connexion puis cliquez sur **Enregistrer**.
