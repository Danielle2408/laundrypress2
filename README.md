# Laundrypress

Laundrypress est une application Windows de gestion de pressing. Elle couvre les
dépôts, les commandes, les retraits, la caisse, les clients, les incidents, les
factures PDF, les rappels WhatsApp et les statistiques.

## Prérequis

- Windows avec le SDK .NET 10.
- Un serveur PostgreSQL accessible et une base créée avec un compte autorisé à
  initialiser son schéma. Utiliser une base dédiée pour le développement.

## Installation locale

Exécuter dans PowerShell :

~~~powershell
git clone https://github.com/Danielle2408/laundrypress2.git
Set-Location laundrypress2
Copy-Item appsettings.example.json appsettings.json
~~~

Dans `appsettings.json`, renseigner l’hôte, le port, la base, l’utilisateur et le
mot de passe PostgreSQL dans la section `BaseDeDonnees`. La configuration locale
est ignorée par Git. Au premier démarrage, l’application initialise le schéma
de la base configurée.

~~~powershell
dotnet run --project Laundrypress.App -c Release
~~~

## Compilation et tests

~~~powershell
dotnet restore
dotnet build -c Release --no-restore
dotnet test -c Release --no-build
~~~

Le workflow GitHub Actions exécute ces étapes sous Windows. Les tests
d’intégration PostgreSQL nécessitent la variable `LAUNDRYPRESS_TEST_DB` avec
une chaîne de connexion vers une base dédiée dont le nom se termine par `_test`.

## Structure

- `Laundrypress.App/` contient les vues et modèles de présentation WPF, les
  services métier, les ressources XAML et les dépôts Dapper.
- `Laundrypress.Tests/` contient les tests xUnit.
- `Database/` contient le schéma PostgreSQL et les données initiales.

## Contribution

Partir de `main` à jour et créer une branche par lot ou correctif. Ouvrir une
pull request vers `main`, indiquer les vérifications effectuées et attendre que
le job `build` soit vert avant la fusion. Supprimer la branche de travail après
fusion lorsqu’elle n’est plus utilisée.
