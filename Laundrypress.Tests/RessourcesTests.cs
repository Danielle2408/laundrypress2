using System.Reflection;
using System.Text.RegularExpressions;

namespace Laundrypress.Tests;

/// <summary>
/// Vérifie que les scripts SQL sont correctement embarqués et cohérents.
/// </summary>
public class RessourcesTests
{
    private static string LireRessource(string nom)
    {
        var assembly = typeof(Laundrypress.App.App).Assembly;
        using var flux = assembly.GetManifestResourceStream(nom)
            ?? throw new InvalidOperationException($"Ressource '{nom}' introuvable.");
        using var lecteur = new StreamReader(flux, System.Text.Encoding.UTF8);
        return lecteur.ReadToEnd();
    }

    [Fact]
    public void SchemaSql_EstLisible()
    {
        var contenu = LireRessource("schema.sql");
        Assert.False(string.IsNullOrWhiteSpace(contenu));
    }

    [Fact]
    public void SchemaSql_EmbarqueLaMigrationTraçabiliteDesIncidents()
    {
        var assembly = typeof(Laundrypress.App.App).Assembly;
        Assert.Single(assembly.GetManifestResourceNames(), n => n == "schema.sql");

        var contenu = LireRessource("schema.sql");
        var tableIncident = Regex.Match(contenu,
            @"CREATE TABLE IF NOT EXISTS incident\s*\((?<colonnes>.*?)\);",
            RegexOptions.Singleline | RegexOptions.IgnoreCase);
        Assert.True(tableIncident.Success, "La définition de la table incident doit exister.");
        foreach (var colonne in new[] { "utilisateur_id", "date_resolution", "resolu_par" })
        {
            Assert.Contains(colonne, tableIncident.Groups["colonnes"].Value, StringComparison.OrdinalIgnoreCase);
            Assert.Contains($"ALTER TABLE incident ADD COLUMN IF NOT EXISTS {colonne}", contenu, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Contains("CREATE INDEX IF NOT EXISTS idx_incident_commande ON incident(commande_id)", contenu, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CREATE INDEX IF NOT EXISTS idx_incident_resolu ON incident(resolu)", contenu, StringComparison.OrdinalIgnoreCase);
        Assert.Matches(@"VALUES\s*\(\s*3\s*,\s*'Traçabilité des incidents'\s*\)", contenu);
    }

    [Fact]
    public void SeedSql_EstLisible()
    {
        var contenu = LireRessource("seed.sql");
        Assert.False(string.IsNullOrWhiteSpace(contenu));
    }

    [Fact]
    public void SchemaSql_ContientCreateTablePourLes13Tables()
    {
        var contenu = LireRessource("schema.sql");

        // 12 tables métier + schema_version = 13 tables
        var tablesAttendues = new[]
        {
            "schema_version", "utilisateur", "client", "service",
            "type_vetement", "tarif", "commande", "ligne_commande",
            "paiement", "incident", "historique_statut", "notification_client", "parametre"
        };

        foreach (var table in tablesAttendues)
        {
            Assert.Contains(
                $"CREATE TABLE IF NOT EXISTS {table}",
                contenu,
                StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void SeedSql_ContientChemiseEtNettoyageASec()
    {
        var contenu = LireRessource("seed.sql");

        Assert.Contains("Chemise", contenu);
        Assert.Contains("Nettoyage à sec", contenu);
    }

    [Fact]
    public void SeedSql_ContientExactement16Tarifs()
    {
        var contenu = LireRessource("seed.sql");

        // Chaque ligne de tarif dans les VALUES contient un tuple ('Service', 'Vêtement', prix).
        // On compte les lignes qui matchent ce pattern dans les blocs INSERT INTO tarif.
        // On extrait les blocs VALUES des INSERT INTO tarif et on compte les tuples.
        var matchesTarif = Regex.Matches(contenu, @"\(\s*'[^']+'\s*,\s*'[^']+'\s*,\s*\d+\s*\)");

        Assert.Equal(16, matchesTarif.Count);
    }

    [Fact]
    public void SchemaSql_ContientCommentaireEtVersion2()
    {
        var contenu = LireRessource("schema.sql");

        Assert.Contains("commentaire", contenu, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ALTER TABLE historique_statut ADD COLUMN IF NOT EXISTS commentaire", contenu, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("schema_version", contenu, StringComparison.OrdinalIgnoreCase);
        Assert.Matches(@"VALUES\s*\(\s*2\s*,", contenu);
    }

    [Fact]
    public void SeedDemo_EstEmbarqueEtSansSuppressionDestructive()
    {
        var contenu=LireRessource("seed_demo.sql");
        Assert.Contains("[DEMO]",contenu);Assert.Contains("@demo.laundrypress",contenu);
        Assert.DoesNotContain("DROP ",contenu,StringComparison.OrdinalIgnoreCase);Assert.DoesNotContain("TRUNCATE",contenu,StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void SchemaSql_ContientMigrationUniciteLoginVersion4()
    {
        var contenu=LireRessource("schema.sql");
        Assert.Contains("CREATE UNIQUE INDEX IF NOT EXISTS ux_utilisateur_login_lower ON utilisateur (lower(login))",contenu,StringComparison.OrdinalIgnoreCase);
        Assert.Contains("unique_violation",contenu,StringComparison.OrdinalIgnoreCase);
        Assert.Matches("VALUES\\s*\\(\\s*4\\s*,",contenu);
    }

    [Fact]
    public void SchemaSql_ContientMigrationWhatsAppVersion5()
    {
        var contenu=LireRessource("schema.sql");
        Assert.Contains("accepte_whatsapp",contenu,StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CREATE TABLE IF NOT EXISTS notification_client",contenu,StringComparison.OrdinalIgnoreCase);
        Assert.Matches("VALUES\\s*\\(\\s*5\\s*,\\s*'Consentement WhatsApp",contenu);
        Assert.Contains("ix_notification_client_commande_type_date",contenu,StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ix_notification_client_client",contenu,StringComparison.OrdinalIgnoreCase);
        Assert.Contains("UPDATE parametre SET valeur = 'laundrypress' WHERE cle = 'nom_pressing'",contenu,StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void SchemaSql_ContientArticlesPersonnalisesEtTypeAutre()
    {
        var contenu=LireRessource("schema.sql");
        Assert.Contains("INSERT INTO type_vetement (nom) VALUES ('Autre')",contenu,StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ADD COLUMN IF NOT EXISTS libelle_personnalise",contenu,StringComparison.OrdinalIgnoreCase);
        Assert.Contains("'Pret'",contenu,StringComparison.OrdinalIgnoreCase);
        Assert.Matches("VALUES\\s*\\(\\s*6\\s*,\\s*'Articles personnalisés",contenu);
    }
}
