# Tests d'intégration PostgreSQL

Les tests d'intégration sont ignorés si `LAUNDRYPRESS_TEST_DB` n'est pas définie. La variable contient une chaîne de connexion PostgreSQL ; ne la partagez pas et ne la placez pas dans un fichier suivi par Git.

Par sécurité, la fixture refuse toute base dont le nom ne se termine pas par `_test`. Créez une base dédiée avant le lancement, puis définissez la variable dans votre session PowerShell :

```powershell
$env:LAUNDRYPRESS_TEST_DB = "Host=localhost;Port=5432;Database=laundrypress_test;Username=...;Password=..."
dotnet test --filter "Category=Integration"
```

Le test des statistiques applique le schéma idempotent, vérifie toutes les requêtes sur une période sans données, insère un jeu de données isolé et supprime les lignes créées en fin de test. Le mot de passe n'est jamais écrit dans les journaux ni affiché par la fixture.
