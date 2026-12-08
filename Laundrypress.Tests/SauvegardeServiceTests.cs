using Laundrypress.App.Models;
using Laundrypress.App.Services;

namespace Laundrypress.Tests;

/// <summary>
/// Tests de SauvegardeService : TrouverPgDump et ConstruireArguments.
/// Aucune dépendance à pg_dump réel ni à PostgreSQL.
/// </summary>
public class SauvegardeServiceTests
{
    // ==================== TROUVER PG_DUMP ====================

    [Fact]
    public void TrouverPgDump_FichierExiste_RenvoieChemin()
    {
        // Simule un système de fichiers avec pg_dump dans la version 16
        var cheminAttendu = @"C:\Program Files\PostgreSQL\16\bin\pg_dump.exe";

        var resultat = SauvegardeService.TrouverPgDump(
            fichierExiste: chemin => chemin == cheminAttendu,
            dossiersCandidats: new[] { @"C:\Program Files\PostgreSQL\16\bin" });

        Assert.Equal(cheminAttendu, resultat);
    }

    [Fact]
    public void TrouverPgDump_RienNExiste_RenvoieNull()
    {
        var resultat = SauvegardeService.TrouverPgDump(
            fichierExiste: _ => false,
            dossiersCandidats: new[] { @"C:\rien\ici" });

        Assert.Null(resultat);
    }

    [Fact]
    public void TrouverPgDump_PlusieursVersions_ChoisitLaPlusRecente()
    {
        // Même si le dossier 14 est fourni avant le 16, le service doit choisir 16
        var chemin16 = @"C:\Program Files\PostgreSQL\16\bin\pg_dump.exe";
        var chemin14 = @"C:\Program Files\PostgreSQL\14\bin\pg_dump.exe";

        var resultat = SauvegardeService.TrouverPgDump(
            fichierExiste: chemin => chemin == chemin16 || chemin == chemin14,
            dossiersCandidats: new[]
            {
                @"C:\Program Files\PostgreSQL\14\bin",
                @"C:\Program Files\PostgreSQL\9.6\bin",
                @"C:\Program Files\PostgreSQL\16\bin"
            });

        Assert.Equal(chemin16, resultat);
    }

    // ==================== CONSTRUIRE ARGUMENTS ====================

    [Fact]
    public void ConstruireArguments_ContientHotePortUtilisateurBase()
    {
        var p = new ParametresConnexion("monserveur", 5433, "mabase", "monutilisateur", "secret");
        var args = SauvegardeService.ConstruireArguments(p, @"C:\backup\fichier.backup");

        Assert.Contains("-h monserveur", args);
        Assert.Contains("-p 5433", args);
        Assert.Contains("-U monutilisateur", args);
        Assert.Contains("-d mabase", args);
    }

    [Fact]
    public void ConstruireArguments_ContientFormatPersonnalise()
    {
        var p = new ParametresConnexion();
        var args = SauvegardeService.ConstruireArguments(p, @"C:\fichier.backup");

        Assert.Contains("-F c", args);
    }

    [Fact]
    public void ConstruireArguments_CheminEntreGuillemets()
    {
        var p = new ParametresConnexion();
        var chemin = @"C:\mes documents\ma sauvegarde.backup";
        var args = SauvegardeService.ConstruireArguments(p, chemin);

        // Le chemin doit être entre guillemets pour gérer les espaces
        Assert.Contains($"\"{chemin}\"", args);
    }

    [Fact]
    public void ConstruireArguments_NeContientPasLeMotDePasse()
    {
        var motDePasse = "MonSecret123!";
        var p = new ParametresConnexion(MotDePasse: motDePasse);
        var args = SauvegardeService.ConstruireArguments(p, @"C:\fichier.backup");

        // Le mot de passe ne doit JAMAIS apparaître dans les arguments
        Assert.DoesNotContain(motDePasse, args);
        Assert.DoesNotContain("secret", args, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("password", args, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ConstruireArguments_CheminVide_LanceException()
    {
        var p = new ParametresConnexion();
        Assert.Throws<ArgumentException>(() => SauvegardeService.ConstruireArguments(p, ""));
    }

    [Fact]
    public void ConstruireArguments_ParametresNull_LanceException()
    {
        Assert.Throws<ArgumentNullException>(() => SauvegardeService.ConstruireArguments(null!, @"C:\fichier.backup"));
    }
}
