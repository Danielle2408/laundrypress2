using Laundrypress.App.Data;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;

namespace Laundrypress.App.Services;

/// <summary>
/// Résultat d'une tentative d'authentification.
/// </summary>
public record ResultatConnexion(
    bool Succes,
    string Message,
    Utilisateur? Utilisateur = null,
    bool DoitChangerMotDePasse = false);

/// <summary>
/// Résultat d'une opération métier simple (changement de mot de passe, etc.).
/// </summary>
public record ResultatOperation(bool Succes, string Message);

/// <summary>
/// Centralise l'authentification, le contrôle des tentatives,
/// la gestion des mots de passe et les règles d'autorisation par rôle.
/// </summary>
public class AuthService
{
    private const int TentativesMaxAvantBlocage = 5;
    private static readonly TimeSpan DureeBlocage = TimeSpan.FromSeconds(30);

    // Hash BCrypt valide utilisé lorsqu'un identifiant n'existe pas, afin d'égaliser
    // le temps de réponse et d'empêcher l'énumération des comptes par chronométrage.
    private const string HashFactice = "$2a$11$N9qo8uLOickgx2ZMRZoMyeIjZAgcfl7p92ldGxad68LJZdL17lhWy";

    private readonly IUtilisateurRepository _depotUtilisateurs;
    private readonly Func<DateTime> _horloge;
    private readonly Dictionary<string, EtatTentative> _tentatives = new(StringComparer.Ordinal);
    private readonly object _verrouTentatives = new();

    private sealed class EtatTentative
    {
        public int Echecs { get; set; }
        public DateTime? BloqueJusqua { get; set; }
    }

    public AuthService(IUtilisateurRepository depot, Func<DateTime>? horloge = null)
    {
        _depotUtilisateurs = depot ?? throw new ArgumentNullException(nameof(depot));
        _horloge = horloge ?? (() => DateTime.Now);
    }

    /// <summary>
    /// Tente d'authentifier un employé et ouvre la session si les contrôles réussissent.
    /// </summary>
    public ResultatConnexion Connecter(string login, string motDePasse)
    {
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(motDePasse))
            return new ResultatConnexion(false, "Saisissez votre identifiant et votre mot de passe");

        var identifiantConnexionNettoye = login.Trim();
        var cleTentativesConnexion = identifiantConnexionNettoye.ToLowerInvariant();
        var heureActuelle = _horloge();

        // Vérifie un éventuel blocage temporaire pour cet identifiant
        lock (_verrouTentatives)
        {
            if (_tentatives.TryGetValue(cleTentativesConnexion, out var etatTentativesConnexion) && etatTentativesConnexion.BloqueJusqua.HasValue)
            {
                if (heureActuelle < etatTentativesConnexion.BloqueJusqua.Value)
                {
                    var secondesAvantNouvelEssai = Math.Max(1, (int)Math.Ceiling((etatTentativesConnexion.BloqueJusqua.Value - heureActuelle).TotalSeconds));
                    return new ResultatConnexion(false, $"Trop de tentatives. Réessayez dans {secondesAvantNouvelEssai} secondes.");
                }

                // Le délai de 30 secondes est écoulé : on réinitialise le compteur
                _tentatives.Remove(cleTentativesConnexion);
            }
        }

        Utilisateur? utilisateur;
        try
        {
            utilisateur = _depotUtilisateurs.ObtenirParLogin(identifiantConnexionNettoye);
        }
        catch (Exception exceptionAuthentification)
        {
            Journal.Erreur("Erreur d'accès à la base lors de la connexion", exceptionAuthentification);
            return new ResultatConnexion(false, "Une erreur est survenue lors de l’accès aux données. Consultez le journal pour le détail.");
        }

        if (utilisateur is null)
        {
            // Vérification BCrypt factice pour maintenir un temps de réponse constant
            Verifier(motDePasse, HashFactice);
            Journal.Info($"Échec de connexion pour l'identifiant : {identifiantConnexionNettoye}");
            return EnregistrerEchecEtConstruireReponse(cleTentativesConnexion, heureActuelle);
        }

        if (!Verifier(motDePasse, utilisateur.MotDePasseHash))
        {
            Journal.Info($"Échec de connexion pour l'identifiant : {identifiantConnexionNettoye}");
            return EnregistrerEchecEtConstruireReponse(cleTentativesConnexion, heureActuelle);
        }

        if (!utilisateur.Actif)
        {
            Journal.Info($"Tentative de connexion sur compte désactivé : {identifiantConnexionNettoye}");
            return new ResultatConnexion(false, "Ce compte est désactivé. Contactez l'administrateur.");
        }

        // Succès : remise à zéro du compteur d'échecs et ouverture de session
        lock (_verrouTentatives)
        {
            _tentatives.Remove(cleTentativesConnexion);
        }

        Session.Ouvrir(utilisateur);
        return new ResultatConnexion(
            true,
            "Connexion réussie",
            utilisateur,
            utilisateur.DoitChangerMotDePasse);
    }

    private ResultatConnexion EnregistrerEchecEtConstruireReponse(string cleTentativesConnexion, DateTime heureActuelle)
    {
        lock (_verrouTentatives)
        {
            if (!_tentatives.TryGetValue(cleTentativesConnexion, out var etatTentativesConnexion))
            {
                etatTentativesConnexion = new EtatTentative();
                _tentatives[cleTentativesConnexion] = etatTentativesConnexion;
            }

            etatTentativesConnexion.Echecs++;
            if (etatTentativesConnexion.Echecs >= TentativesMaxAvantBlocage)
                etatTentativesConnexion.BloqueJusqua = heureActuelle.Add(DureeBlocage);
        }

        return new ResultatConnexion(false, "Identifiant ou mot de passe incorrect");
    }

    /// <summary>
    /// Ferme la session utilisateur courante.
    /// </summary>
    public void Deconnecter()
    {
        Session.Fermer();
    }

    public string Hacher(string motDePasse) => MotDePasseHelper.Hacher(motDePasse);

    public bool Verifier(string motDePasse, string hash) => MotDePasseHelper.Verifier(motDePasse, hash);

    /// <summary>
    /// Modifie le mot de passe de l'utilisateur après contrôle des règles de sécurité.
    /// </summary>
    public ResultatOperation ChangerMotDePasse(Utilisateur utilisateur, string ancien, string nouveau)
    {
        ArgumentNullException.ThrowIfNull(utilisateur);

        if (string.IsNullOrEmpty(ancien) || !Verifier(ancien, utilisateur.MotDePasseHash))
            return new ResultatOperation(false, "Le mot de passe actuel est incorrect.");

        if (RegleMotDePasse.Valider(nouveau, ancien) is { } erreurMotDePasse)
            return new ResultatOperation(false, erreurMotDePasse);

        var nouvelleEmpreinteMotDePasse = Hacher(nouveau);

        try
        {
            _depotUtilisateurs.MettreAJourMotDePasse(utilisateur.Id, nouvelleEmpreinteMotDePasse, false);
        }
        catch (Exception exceptionAuthentification)
        {
            Journal.Erreur("Impossible de mettre à jour le mot de passe en base", exceptionAuthentification);
            return new ResultatOperation(false, "Une erreur est survenue lors de l’accès aux données. Consultez le journal pour le détail.");
        }

        utilisateur.MotDePasseHash = nouvelleEmpreinteMotDePasse;
        utilisateur.DoitChangerMotDePasse = false;

        // Met à jour la session en cours si cet utilisateur y est connecté
        if (Session.UtilisateurCourant?.Id == utilisateur.Id)
            Session.Ouvrir(utilisateur);

        return new ResultatOperation(true, "Mot de passe modifié avec succès.");
    }

    // ==================== DROITS D'ACCÈS (SECTION 2) ====================

    /// <summary>
    /// Indique si un rôle donné a le droit d'accéder à un écran.
    /// Règle centralisée ici pour tout le menu et toute la navigation.
    /// </summary>
    public static bool PeutAcceder(RoleUtilisateur role, string nomEcran)
    {
        if (!Ecrans.EstConnu(nomEcran))
            return false;

        return role switch
        {
            RoleUtilisateur.Admin => true,

            RoleUtilisateur.Caissier => nomEcran is Ecrans.Dashboard
                or Ecrans.Commandes
                or Ecrans.Incidents
                or Ecrans.Depot
                or Ecrans.Retrait
                or Ecrans.Caisse
                or Ecrans.Clients
                or Ecrans.Rappels,

            RoleUtilisateur.Operateur => nomEcran is Ecrans.Dashboard
                or Ecrans.Commandes
                or Ecrans.Incidents,

            _ => false
        };
    }

    /// <summary>
    /// Indique si l'utilisateur actuellement connecté peut accéder à l'écran demandé.
    /// </summary>
    public bool PeutAcceder(string nomEcran)
    {
        return Session.EstConnecte && PeutAcceder(Session.UtilisateurCourant!.Role, nomEcran);
    }

    /// <summary>
    /// Seul l'administrateur peut annuler une commande ayant déjà reçu un paiement.
    /// </summary>
    public bool PeutAnnulerCommandePayee() => Session.EstAdmin;

    /// <summary>
    /// Seul l'administrateur peut appliquer une remise manuelle.
    /// </summary>
    public bool PeutAppliquerRemiseManuelle() => Session.EstAdmin;

    /// <summary>
    /// Seuls l'administrateur et le caissier peuvent consulter les montants de recette.
    /// </summary>
    public bool PeutVoirRecette() =>
        Session.UtilisateurCourant?.Role is RoleUtilisateur.Admin or RoleUtilisateur.Caissier;
}
