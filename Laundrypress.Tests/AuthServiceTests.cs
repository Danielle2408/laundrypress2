using Laundrypress.App.Data;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Services;

namespace Laundrypress.Tests;

/// <summary>
/// Tests complets de AuthService avec un faux dépôt en mémoire et une horloge simulée.
/// </summary>
[Collection("EtatStatique")]
public class AuthServiceTests : IDisposable
{
    private sealed class FauxUtilisateurRepository : IUtilisateurRepository
    {
        private readonly List<Utilisateur> _utilisateurs = [];
        private int _prochainId = 1;

        public Exception? ExceptionSimulee { get; set; }

        public Utilisateur? ObtenirParLogin(string login)
        {
            if (ExceptionSimulee is not null)
                throw ExceptionSimulee;

            var propre = login?.Trim();
            if (string.IsNullOrEmpty(propre))
                return null;

            return _utilisateurs.FirstOrDefault(u =>
                string.Equals(u.Login, propre, StringComparison.OrdinalIgnoreCase));
        }

        public void MettreAJourMotDePasse(int utilisateurId, string nouveauHash, bool doitChanger)
        {
            if (ExceptionSimulee is not null)
                throw ExceptionSimulee;

            var utilisateur = _utilisateurs.First(u => u.Id == utilisateurId);
            utilisateur.MotDePasseHash = nouveauHash;
            utilisateur.DoitChangerMotDePasse = doitChanger;
        }

        public int Ajouter(Utilisateur utilisateur)
        {
            utilisateur.Id = _prochainId++;
            _utilisateurs.Add(utilisateur);
            return utilisateur.Id;
        }
    }

    private readonly FauxUtilisateurRepository _depot;
    private DateTime _maintenant;
    private readonly AuthService _auth;

    public AuthServiceTests()
    {
        Session.Fermer();
        ParametreNavigation.Effacer();
        _depot = new FauxUtilisateurRepository();
        _maintenant = new DateTime(2026, 11, 28, 10, 0, 0);
        _auth = new AuthService(_depot, () => _maintenant);
    }

    public void Dispose()
    {
        Session.Fermer();
        ParametreNavigation.Effacer();
    }

    private Utilisateur AjouterUtilisateurTest(
        string login,
        string motDePasse,
        RoleUtilisateur role = RoleUtilisateur.Admin,
        bool actif = true,
        bool doitChanger = false)
    {
        var utilisateur = new Utilisateur
        {
            Nom = "Employé " + login,
            Login = login,
            MotDePasseHash = MotDePasseHelper.Hacher(motDePasse),
            Role = role,
            Actif = actif,
            DoitChangerMotDePasse = doitChanger
        };
        _depot.Ajouter(utilisateur);
        return utilisateur;
    }

    [Fact]
    public void Connecter_IdentifiantsValides_RemplitSessionEtRetourneSucces()
    {
        var admin = AjouterUtilisateurTest("admin", "Secret123", RoleUtilisateur.Admin, actif: true, doitChanger: true);

        var resultat = _auth.Connecter("  ADMIN ", "Secret123");

        Assert.True(resultat.Succes);
        Assert.Same(admin, resultat.Utilisateur);
        Assert.True(resultat.DoitChangerMotDePasse);
        Assert.True(Session.EstConnecte);
        Assert.Same(admin, Session.UtilisateurCourant);
    }

    [Fact]
    public void Connecter_MauvaisMotDePasseEtLoginInconnu_DonnentExactementMemeMessage()
    {
        AjouterUtilisateurTest("caissier", "BonMdp12");

        var echecInconnu = _auth.Connecter("inconnu", "NimporteQuoi");
        var echecMauvaisMdp = _auth.Connecter("caissier", "MauvaisMdp");

        Assert.False(echecInconnu.Succes);
        Assert.False(echecMauvaisMdp.Succes);
        Assert.Equal("Identifiant ou mot de passe incorrect", echecInconnu.Message);
        Assert.Equal(echecInconnu.Message, echecMauvaisMdp.Message);
        Assert.False(Session.EstConnecte);
    }

    [Fact]
    public void Connecter_CompteInactifAvecBonMotDePasse_RefuseSansOuvrirSession()
    {
        AjouterUtilisateurTest("ancien", "Test1234", RoleUtilisateur.Operateur, actif: false);

        var resultat = _auth.Connecter("ancien", "Test1234");

        Assert.False(resultat.Succes);
        Assert.Equal("Ce compte est désactivé. Contactez l'administrateur.", resultat.Message);
        Assert.False(Session.EstConnecte);
    }

    [Theory]
    [InlineData("", "Secret123")]
    [InlineData("admin", "")]
    [InlineData("   ", "   ")]
    public void Connecter_ChampsVides_RetourneMessageExplicite(string login, string motDePasse)
    {
        var resultat = _auth.Connecter(login, motDePasse);

        Assert.False(resultat.Succes);
        Assert.Equal("Saisissez votre identifiant et votre mot de passe", resultat.Message);
    }

    [Fact]
    public void Connecter_CinqEchecs_BloqueTrenteSecondesPuisDebloque()
    {
        AjouterUtilisateurTest("caissier", "BonMdp12");

        for (int i = 0; i < 5; i++)
        {
            var echec = _auth.Connecter("caissier", "FauxMdp");
            Assert.False(echec.Succes);
        }

        // Même avec le bon mot de passe, bloqué pendant 30 secondes
        var bloque = _auth.Connecter("caissier", "BonMdp12");
        Assert.False(bloque.Succes);
        Assert.Contains("Trop de tentatives", bloque.Message);
        Assert.Contains("30 secondes", bloque.Message);

        // Avance de 15 secondes : toujours bloqué (~15 s restantes)
        _maintenant = _maintenant.AddSeconds(15);
        var encoreBloque = _auth.Connecter("caissier", "BonMdp12");
        Assert.False(encoreBloque.Succes);
        Assert.Contains("15 secondes", encoreBloque.Message);

        // Avance encore de 15 secondes (total 30 s) : débloqué
        _maintenant = _maintenant.AddSeconds(15);
        var reussi = _auth.Connecter("caissier", "BonMdp12");
        Assert.True(reussi.Succes);
        Assert.True(Session.EstConnecte);
    }

    [Fact]
    public void Connecter_ExceptionDepot_RetourneMessageBaseInjoignableSansException()
    {
        _depot.ExceptionSimulee = new InvalidOperationException("Serveur arrêté");

        var resultat = _auth.Connecter("admin", "Secret123");

        Assert.False(resultat.Succes);
        Assert.Contains("erreur", resultat.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Deconnecter_VideLaSession()
    {
        AjouterUtilisateurTest("admin", "Secret123");
        _auth.Connecter("admin", "Secret123");
        Assert.True(Session.EstConnecte);

        _auth.Deconnecter();

        Assert.False(Session.EstConnecte);
        Assert.Null(Session.UtilisateurCourant);
    }

    [Fact]
    public void ChangerMotDePasse_RefuseAncienFauxOuReglesNonRespectees()
    {
        var utilisateur = AjouterUtilisateurTest("admin", "Admin123", doitChanger: true);

        Assert.False(_auth.ChangerMotDePasse(utilisateur, "FauxAncien", "Nouveau123").Succes);
        Assert.False(_auth.ChangerMotDePasse(utilisateur, "Admin123", "Abc12").Succes);        // < 8 caractères
        Assert.False(_auth.ChangerMotDePasse(utilisateur, "Admin123", "abcdefghij").Succes);   // sans chiffre
        Assert.False(_auth.ChangerMotDePasse(utilisateur, "Admin123", "123456789").Succes);    // sans lettre
        Assert.False(_auth.ChangerMotDePasse(utilisateur, "Admin123", "Admin123").Succes);     // identique à l'ancien

        Assert.True(utilisateur.DoitChangerMotDePasse);
    }

    [Fact]
    public void ChangerMotDePasse_Valide_EnregistreHashEtLeveDrapeau()
    {
        var utilisateur = AjouterUtilisateurTest("admin", "Admin123", doitChanger: true);
        Session.Ouvrir(utilisateur);

        var resultat = _auth.ChangerMotDePasse(utilisateur, "Admin123", "NouveauMot2026");

        Assert.True(resultat.Succes);
        Assert.False(utilisateur.DoitChangerMotDePasse);
        Assert.NotEqual("NouveauMot2026", utilisateur.MotDePasseHash);
        Assert.True(MotDePasseHelper.Verifier("NouveauMot2026", utilisateur.MotDePasseHash));
        Assert.False(Session.UtilisateurCourant!.DoitChangerMotDePasse);
    }

    [Theory]
    // Admin : accès à tous les 12 écrans
    [InlineData(RoleUtilisateur.Admin, Ecrans.Dashboard, true)]
    [InlineData(RoleUtilisateur.Admin, Ecrans.Depot, true)]
    [InlineData(RoleUtilisateur.Admin, Ecrans.Commandes, true)]
    [InlineData(RoleUtilisateur.Admin, Ecrans.Retrait, true)]
    [InlineData(RoleUtilisateur.Admin, Ecrans.Caisse, true)]
    [InlineData(RoleUtilisateur.Admin, Ecrans.Incidents, true)]
    [InlineData(RoleUtilisateur.Admin, Ecrans.Clients, true)]
    [InlineData(RoleUtilisateur.Admin, Ecrans.Tarifs, true)]
    [InlineData(RoleUtilisateur.Admin, Ecrans.Statistiques, true)]
    [InlineData(RoleUtilisateur.Admin, Ecrans.Utilisateurs, true)]
    [InlineData(RoleUtilisateur.Admin, Ecrans.Parametres, true)]
    [InlineData(RoleUtilisateur.Admin, Ecrans.Rappels, true)]
    // Caissier : Dashboard, Commandes, Incidents, Depot, Retrait, Caisse, Clients
    [InlineData(RoleUtilisateur.Caissier, Ecrans.Dashboard, true)]
    [InlineData(RoleUtilisateur.Caissier, Ecrans.Depot, true)]
    [InlineData(RoleUtilisateur.Caissier, Ecrans.Commandes, true)]
    [InlineData(RoleUtilisateur.Caissier, Ecrans.Retrait, true)]
    [InlineData(RoleUtilisateur.Caissier, Ecrans.Caisse, true)]
    [InlineData(RoleUtilisateur.Caissier, Ecrans.Incidents, true)]
    [InlineData(RoleUtilisateur.Caissier, Ecrans.Clients, true)]
    [InlineData(RoleUtilisateur.Caissier, Ecrans.Rappels, true)]
    [InlineData(RoleUtilisateur.Caissier, Ecrans.Tarifs, false)]
    [InlineData(RoleUtilisateur.Caissier, Ecrans.Statistiques, false)]
    [InlineData(RoleUtilisateur.Caissier, Ecrans.Utilisateurs, false)]
    [InlineData(RoleUtilisateur.Caissier, Ecrans.Parametres, false)]
    // Opérateur : Dashboard, Commandes, Incidents uniquement
    [InlineData(RoleUtilisateur.Operateur, Ecrans.Dashboard, true)]
    [InlineData(RoleUtilisateur.Operateur, Ecrans.Commandes, true)]
    [InlineData(RoleUtilisateur.Operateur, Ecrans.Incidents, true)]
    [InlineData(RoleUtilisateur.Operateur, Ecrans.Depot, false)]
    [InlineData(RoleUtilisateur.Operateur, Ecrans.Retrait, false)]
    [InlineData(RoleUtilisateur.Operateur, Ecrans.Caisse, false)]
    [InlineData(RoleUtilisateur.Operateur, Ecrans.Clients, false)]
    [InlineData(RoleUtilisateur.Operateur, Ecrans.Tarifs, false)]
    [InlineData(RoleUtilisateur.Operateur, Ecrans.Statistiques, false)]
    [InlineData(RoleUtilisateur.Operateur, Ecrans.Utilisateurs, false)]
    [InlineData(RoleUtilisateur.Operateur, Ecrans.Parametres, false)]
    [InlineData(RoleUtilisateur.Operateur, Ecrans.Rappels, false)]
    public void PeutAcceder_MatriceCompleteSection2(RoleUtilisateur role, string ecran, bool attendu)
    {
        Assert.Equal(attendu, AuthService.PeutAcceder(role, ecran));
    }

    [Fact]
    public void PeutAcceder_EcranInconnuOuNonConnecte_RenvoieFaux()
    {
        Assert.False(AuthService.PeutAcceder(RoleUtilisateur.Admin, "Inexistant"));

        Session.Fermer();
        Assert.False(_auth.PeutAcceder(Ecrans.Dashboard));
    }

    [Theory]
    [InlineData(RoleUtilisateur.Admin, true, true, true)]
    [InlineData(RoleUtilisateur.Caissier, false, false, true)]
    [InlineData(RoleUtilisateur.Operateur, false, false, false)]
    public void DroitsSpecifiques_SelonRole(
        RoleUtilisateur role,
        bool peutAnnulerPayee,
        bool peutRemiseManuelle,
        bool peutVoirRecette)
    {
        Session.Ouvrir(new Utilisateur { Nom = "Emp", Login = "emp", Role = role });

        Assert.Equal(peutAnnulerPayee, _auth.PeutAnnulerCommandePayee());
        Assert.Equal(peutRemiseManuelle, _auth.PeutAppliquerRemiseManuelle());
        Assert.Equal(peutVoirRecette, _auth.PeutVoirRecette());
    }

    [Fact]
    public void DroitsSpecifiques_NonConnecte_RenvoientTousFaux()
    {
        Session.Fermer();

        Assert.False(_auth.PeutAnnulerCommandePayee());
        Assert.False(_auth.PeutAppliquerRemiseManuelle());
        Assert.False(_auth.PeutVoirRecette());
    }
}
