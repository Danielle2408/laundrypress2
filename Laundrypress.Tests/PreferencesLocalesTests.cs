using System.Text.Json;
using Laundrypress.App.Services;

namespace Laundrypress.Tests;

public sealed class PreferencesLocalesTests
{
    [Fact]
    public void FichierAbsent_RetourneUnIdentifiantVide()
    {
        var chemin = CheminTemporaire();
        Assert.Equal(string.Empty, new PreferencesLocales(chemin).LireDernierIdentifiant());
    }

    [Fact]
    public void IdentifiantEstPersisteEtLeJsonNeContientAucuneAutreCle()
    {
        var chemin = CheminTemporaire();
        var preferences = new PreferencesLocales(chemin);
        preferences.EnregistrerDernierIdentifiant("agent.local");

        Assert.Equal("agent.local", preferences.LireDernierIdentifiant());
        using var document = JsonDocument.Parse(File.ReadAllText(chemin));
        var proprietes = document.RootElement.EnumerateObject().ToArray();
        Assert.Single(proprietes);
        Assert.Equal("DernierIdentifiant", proprietes[0].Name);
        Assert.Equal("agent.local", proprietes[0].Value.GetString());
        Assert.DoesNotContain("password", File.ReadAllText(chemin), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void JsonInvalide_RetourneVideSansException()
    {
        var chemin = CheminTemporaire();
        Directory.CreateDirectory(Path.GetDirectoryName(chemin)!);
        File.WriteAllText(chemin, "{ invalide");
        Assert.Equal(string.Empty, new PreferencesLocales(chemin).LireDernierIdentifiant());
    }

    [Fact]
    public void DossierNonAccessible_NeFaitPasPlanterLaConnexion()
    {
        var racine = Path.Combine(Path.GetTempPath(), "Laundrypress-tests", Guid.NewGuid().ToString("N"), "bloqueur");
        Directory.CreateDirectory(Path.GetDirectoryName(racine)!);
        File.WriteAllText(racine, "fichier empêchant la création du dossier");
        var preferences = new PreferencesLocales(Path.Combine(racine, "preferences.json"));

        var exception = Record.Exception(() => preferences.EnregistrerDernierIdentifiant("agent.local"));
        Assert.Null(exception);
        Assert.Equal(string.Empty, preferences.LireDernierIdentifiant());
    }

    private static string CheminTemporaire() => Path.Combine(Path.GetTempPath(), "Laundrypress-tests", Guid.NewGuid().ToString("N"), "preferences.json");
}
