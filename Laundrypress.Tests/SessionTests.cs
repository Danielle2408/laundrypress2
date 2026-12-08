using Laundrypress.App.Models;
using Laundrypress.App.Services;
using Laundrypress.App.Helpers;

namespace Laundrypress.Tests;

/// <summary>
/// Tests de la gestion de session statique.
/// Regroupés dans une collection dédiée pour éviter les interférences en parallèle.
/// </summary>
[Collection("EtatStatique")]
public class SessionTests : IDisposable
{
    public SessionTests()
    {
        Session.Fermer();
        ParametreNavigation.Effacer();
    }

    public void Dispose()
    {
        Session.Fermer();
        ParametreNavigation.Effacer();
    }

    [Fact]
    public void EtatInitial_SessionFermee()
    {
        Assert.Null(Session.UtilisateurCourant);
        Assert.False(Session.EstConnecte);
        Assert.False(Session.EstAdmin);
    }

    [Fact]
    public void Ouvrir_RemplitUtilisateurEtEstConnecte()
    {
        var utilisateur = new Utilisateur
        {
            Id = 1,
            Nom = "Jean-Paul Mbarga",
            Login = "jpmbarga",
            Role = RoleUtilisateur.Caissier,
            Actif = true
        };

        Session.Ouvrir(utilisateur);

        Assert.Same(utilisateur, Session.UtilisateurCourant);
        Assert.True(Session.EstConnecte);
        Assert.False(Session.EstAdmin);
    }

    [Theory]
    [InlineData(RoleUtilisateur.Admin, true)]
    [InlineData(RoleUtilisateur.Caissier, false)]
    [InlineData(RoleUtilisateur.Operateur, false)]
    public void EstAdmin_VraiUniquementPourRoleAdmin(RoleUtilisateur role, bool attendu)
    {
        Session.Ouvrir(new Utilisateur { Nom = "Employé", Login = "emp", Role = role });

        Assert.Equal(attendu, Session.EstAdmin);
    }

    [Fact]
    public void Fermer_RemetToutAZero()
    {
        Session.Ouvrir(new Utilisateur { Nom = "Admin", Login = "admin", Role = RoleUtilisateur.Admin });
        Session.Fermer();

        Assert.Null(Session.UtilisateurCourant);
        Assert.False(Session.EstConnecte);
        Assert.False(Session.EstAdmin);
    }

    [Fact]
    public void OuvrirEtFermer_DeclenchentEvenementChangee()
    {
        var appels = 0;
        void Gestionnaire(object? sender, EventArgs e) => appels++;

        Session.Changee += Gestionnaire;
        try
        {
            Session.Ouvrir(new Utilisateur { Nom = "Test", Login = "test", Role = RoleUtilisateur.Caissier });
            Session.Fermer();

            Assert.Equal(2, appels);
        }
        finally
        {
            Session.Changee -= Gestionnaire;
        }
    }

    [Fact]
    public void Ouvrir_Null_LeveArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Session.Ouvrir(null!));
    }
}
