using Laundrypress.App.Models;

namespace Laundrypress.Tests;

/// <summary>
/// Tests de la grille éditable GrillePrix (logique pure sans WPF ni base de données).
/// </summary>
public class GrillePrixTests
{
    private static readonly List<TypeVetement> _types =
    [
        new() { Id = 1, Nom = "Chemise" },
        new() { Id = 2, Nom = "Pantalon" }
    ];

    private static readonly List<Service> _services =
    [
        new() { Id = 10, Nom = "Lavage", Actif = true },
        new() { Id = 20, Nom = "Repassage", Actif = true }
    ];

    private static readonly List<Tarif> _tarifs =
    [
        new() { Id = 1, TypeVetementId = 1, ServiceId = 10, Prix = 500m },
        new() { Id = 2, TypeVetementId = 2, ServiceId = 10, Prix = 700m }
    ];

    private static GrillePrix CreerGrilleChargee()
    {
        var grille = new GrillePrix();
        grille.Charger(_types, _services, _tarifs);
        return grille;
    }

    [Fact]
    public void Charger_AucuneModificationNiErreur()
    {
        var grille = CreerGrilleChargee();

        Assert.Equal(0, grille.NombreModifications);
        Assert.Empty(grille.ObtenirModifications());
        Assert.False(grille.AUneErreur);
        Assert.Empty(grille.ObtenirErreurs());
        Assert.False(grille.EstModifiee(1, 10));
        Assert.Equal(500m, grille.ObtenirValeur(1, 10));
        Assert.Null(grille.ObtenirValeur(1, 20));
    }

    [Fact]
    public void DefinirTexte_ModifierCellule_EstListeeDansModifications()
    {
        var grille = CreerGrilleChargee();

        grille.DefinirTexte(1, 10, "650");

        Assert.True(grille.EstModifiee(1, 10));
        Assert.Equal(1, grille.NombreModifications);

        var modifs = grille.ObtenirModifications();
        Assert.Single(modifs);
        Assert.Equal(new ModificationPrix(10, 1, 650m), modifs[0]);
    }

    [Fact]
    public void DefinirTexte_RemettreValeurOrigine_RetireModification()
    {
        var grille = CreerGrilleChargee();

        grille.DefinirTexte(1, 10, "900");
        Assert.Equal(1, grille.NombreModifications);

        grille.DefinirTexte(1, 10, "500");
        Assert.False(grille.EstModifiee(1, 10));
        Assert.Equal(0, grille.NombreModifications);
        Assert.Empty(grille.ObtenirModifications());
    }

    [Fact]
    public void DefinirTexte_ViderCelluleAvecPrix_DonneModificationPrixNull()
    {
        var grille = CreerGrilleChargee();

        grille.DefinirTexte(1, 10, "");

        Assert.True(grille.EstModifiee(1, 10));
        Assert.Null(grille.ObtenirValeur(1, 10));
        var modifs = grille.ObtenirModifications();
        Assert.Single(modifs);
        Assert.Equal(new ModificationPrix(10, 1, null), modifs[0]);
    }

    [Fact]
    public void DefinirTexte_SaisirDansCelluleVide_AjoutePrix()
    {
        var grille = CreerGrilleChargee();

        grille.DefinirTexte(1, 20, "1 500 FCFA");

        Assert.True(grille.EstModifiee(1, 20));
        Assert.Equal(1500m, grille.ObtenirValeur(1, 20));
        var modifs = grille.ObtenirModifications();
        Assert.Single(modifs);
        Assert.Equal(new ModificationPrix(20, 1, 1500m), modifs[0]);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("-50")]
    [InlineData("12.5")]
    [InlineData("10000001")]
    public void DefinirTexte_TexteInvalide_ErreurEtAucuneModificationRetenue(string texteInvalide)
    {
        var grille = CreerGrilleChargee();

        grille.DefinirTexte(1, 10, texteInvalide);

        Assert.True(grille.AUneErreur);
        Assert.True(grille.EstEnErreur(1, 10));
        Assert.Equal("Saisissez un montant entier positif", grille.ObtenirErreurCellule(1, 10));
        Assert.Single(grille.ObtenirErreurs());

        // La valeur d'origine est préservée, aucune modification n'est retenue
        Assert.Equal(500m, grille.ObtenirValeur(1, 10));
        Assert.False(grille.EstModifiee(1, 10));
        Assert.Equal(0, grille.NombreModifications);
    }

    [Fact]
    public void Annuler_RestaureToutesLesValeursEtEffaceErreurs()
    {
        var grille = CreerGrilleChargee();
        grille.DefinirTexte(1, 10, "999");
        grille.DefinirTexte(1, 20, "300");
        grille.DefinirTexte(2, 10, "abc");

        grille.Annuler();

        Assert.Equal(0, grille.NombreModifications);
        Assert.False(grille.AUneErreur);
        Assert.Equal(500m, grille.ObtenirValeur(1, 10));
        Assert.Null(grille.ObtenirValeur(1, 20));
        Assert.Equal(700m, grille.ObtenirValeur(2, 10));
    }

    [Fact]
    public void ValiderEnregistrement_MetAJourOrigineEtRemetModificationsAZero()
    {
        var grille = CreerGrilleChargee();
        grille.DefinirTexte(1, 10, "650");
        grille.DefinirTexte(2, 10, "");
        grille.DefinirTexte(1, 20, "400");
        Assert.Equal(3, grille.NombreModifications);

        grille.ValiderEnregistrement();

        Assert.Equal(0, grille.NombreModifications);
        Assert.Empty(grille.ObtenirModifications());
        Assert.Equal(650m, grille.ObtenirValeur(1, 10));
        Assert.Null(grille.ObtenirValeur(2, 10));
        Assert.Equal(400m, grille.ObtenirValeur(1, 20));

        // Remettre à l'ancienne valeur initiale (500) compte désormais comme une modification par rapport à 650
        grille.DefinirTexte(1, 10, "500");
        Assert.True(grille.EstModifiee(1, 10));
        Assert.Equal(1, grille.NombreModifications);
    }
}
