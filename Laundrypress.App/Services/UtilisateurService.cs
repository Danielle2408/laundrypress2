using Laundrypress.App.Data;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;

namespace Laundrypress.App.Services;

/// <summary>Cas d'usage de gestion des comptes, indépendant de Session et de WPF.</summary>
public sealed class UtilisateurService
{
    private readonly IUtilisateurRepository _depotUtilisateurs; // POLYMORPHISME : le service appelle le dépôt fourni via son interface.
    private readonly IContexteUtilisateur _contexte;
    private readonly Func<bool> _peutGererUtilisateurs;
    public UtilisateurService(IUtilisateurRepository depot, IContexteUtilisateur contexte, Func<bool> autorise)
    { _depotUtilisateurs = depot; _contexte = contexte; _peutGererUtilisateurs = autorise; }

    public IReadOnlyList<UtilisateurListeItem> ObtenirTous() => Autoriser() ? _depotUtilisateurs.ObtenirTous() : Array.Empty<UtilisateurListeItem>();
    public Task<ResultatUtilisateurs<IReadOnlyList<UtilisateurListeItem>>> ObtenirTousAsync() => Task.Run(() =>
    {
        if (!Autoriser()) return new ResultatUtilisateurs<IReadOnlyList<UtilisateurListeItem>>(false, "Accès refusé");
        try { return new ResultatUtilisateurs<IReadOnlyList<UtilisateurListeItem>>(true, "", _depotUtilisateurs.ObtenirTous()); }
        catch (Exception ex) { Journal.Erreur("Chargement des comptes utilisateurs impossible", ex); return new(false, "Une erreur est survenue lors de l’accès aux données. Consultez le journal pour le détail."); }
    });
    public Task<ResultatUtilisateurs<UtilisateurListeItem>> CreerAsync(string nom,string login,RoleUtilisateur role,string motDePasseInitial)=>Task.Run(()=>Creer(nom,login,role,motDePasseInitial));
    public Task<ResultatUtilisateurs<UtilisateurListeItem>> ModifierAsync(int id,string nom,string login,RoleUtilisateur role)=>Task.Run(()=>Modifier(id,nom,login,role));
    public Task<ResultatUtilisateurs<bool>> ChangerEtatAsync(int id,bool actif)=>Task.Run(()=>ChangerEtat(id,actif));
    public Task<ResultatUtilisateurs<bool>> ReinitialiserMotDePasseAsync(int id,string nouveauMotDePasse)=>Task.Run(()=>ReinitialiserMotDePasseAvecValeur(id,nouveauMotDePasse));
    public string GenererMotDePasseTemporaire()=>GenerateurMotDePasse.Generer();
    public Utilisateur? ObtenirParId(int id) => Autoriser() ? _depotUtilisateurs.ObtenirParId(id) : null;

    public ResultatUtilisateurs<UtilisateurListeItem> Creer(string nom, string login, RoleUtilisateur role, string motDePasse)
    {
        if (!Autoriser()) return Refus<UtilisateurListeItem>();
        var erreurs = Valider(nom, login, motDePasse);
        if(!Enum.IsDefined(role)) erreurs["Role"]="Le rôle est invalide.";
        if (erreurs.Count > 0) return new(false, "Vérifiez les champs signalés.", ErreursChamps: erreurs);
        try
        {
            var u = new Utilisateur { Nom=nom.Trim(), Login=login.Trim().ToLowerInvariant(), Role=role, Actif=true, DoitChangerMotDePasse=true, MotDePasseHash=MotDePasseHelper.Hacher(motDePasse) };
            u.Id = _depotUtilisateurs.Ajouter(u);
            Journal.Info($"Création utilisateur '{u.Login}' par '{courantLogin()}'.");
            return new(true, "Utilisateur créé.", Projection(u));
        }
        catch (LoginDejaPrisException) { return new(false, "Cet identifiant est déjà utilisé", ErreursChamps: new Dictionary<string,string>{{"Login","Cet identifiant est déjà utilisé"}}); }
        catch(Exception ex) { Journal.Erreur("Création utilisateur impossible",ex); return new(false,"Une erreur est survenue lors de l’accès aux données. Consultez le journal pour le détail."); }
    }

    public ResultatUtilisateurs<UtilisateurListeItem> Modifier(int id, string nom, string login, RoleUtilisateur role)
    {
        if (!Autoriser()) return Refus<UtilisateurListeItem>();
        var courant = _contexte.UtilisateurCourant;
        if (courant is null) return new(false,"Vous devez être connecté.");
        var erreurs = Valider(nom,login,null);
        if(!Enum.IsDefined(role)) erreurs["Role"]="Le rôle est invalide.";
        try { if (_depotUtilisateurs.LoginExiste(login,id)) erreurs["Login"]="Cet identifiant est déjà utilisé"; }
        catch(Exception ex) { Journal.Erreur("Vérification de l'identifiant utilisateur impossible",ex); return new(false,"Une erreur est survenue lors de l’accès aux données. Consultez le journal pour le détail."); }
        if (erreurs.Count>0) return new(false,"Vérifiez les champs signalés.",ErreursChamps:erreurs);
        Utilisateur? existant;
        try { existant=_depotUtilisateurs.ObtenirParId(id); }
        catch(Exception ex) { Journal.Erreur("Lecture du compte utilisateur impossible",ex); return new(false,"Une erreur est survenue lors de l’accès aux données. Consultez le journal pour le détail."); }
        if (existant is null) return new(false,"Utilisateur introuvable.");
        if (id==courant.Id && role!=courant.Role) return new(false,ReglesUtilisateurs.RaisonComptePropre);
        int adminsActifs;
        try { adminsActifs=_depotUtilisateurs.CompterAdminsActifs(); }
        catch(Exception ex) { Journal.Erreur("Comptage des administrateurs actifs impossible",ex); return new(false,"Une erreur est survenue lors de l’accès aux données. Consultez le journal pour le détail."); }
        var evaluation=ReglesUtilisateurs.Evaluer(existant,courant,adminsActifs);
        if(role!=existant.Role && !evaluation.PeutChangerRole) return new(false,evaluation.RaisonChangerRole??ReglesUtilisateurs.RaisonDernierAdmin);
        var item = Projection(existant); item.Nom=nom.Trim(); item.Login=login.Trim(); item.Role=role;
        ResultatChangementAdmin resultat;
        try { resultat=_depotUtilisateurs.Modifier(item,courant.Id); }
        catch(LoginDejaPrisException) { return new(false,"Cet identifiant est déjà utilisé",ErreursChamps:new Dictionary<string,string>{{"Login","Cet identifiant est déjà utilisé"}}); }
        catch(Exception ex) { Journal.Erreur("Modification du compte utilisateur impossible",ex); return new(false,"Une erreur est survenue lors de l’accès aux données. Consultez le journal pour le détail."); }
        if (resultat==ResultatChangementAdmin.DernierAdmin) return new(false,ReglesUtilisateurs.RaisonDernierAdmin);
        if (resultat==ResultatChangementAdmin.NonTrouve) return new(false,"Utilisateur introuvable.");
        Journal.Info($"Modification utilisateur '{item.Login}' par '{courant.Login}'.");
        return new(true,"Utilisateur modifié.",item);
    }

    public ResultatUtilisateurs<bool> ChangerEtat(int id, bool actif)
    {
        if (!Autoriser()) return Refus<bool>();
        var courant=_contexte.UtilisateurCourant;
        if(courant is null) return new(false,"Vous devez être connecté.");
        if(id==courant.Id && !actif) return new(false,ReglesUtilisateurs.RaisonComptePropre);
        Utilisateur? cible;
        try { cible=_depotUtilisateurs.ObtenirParId(id); }
        catch(Exception ex) { Journal.Erreur("Lecture du compte utilisateur impossible",ex); return new(false,"Une erreur est survenue lors de l’accès aux données. Consultez le journal pour le détail."); }
        if(cible is null) return new(false,"Utilisateur introuvable.");
        int adminsActifs;
        try { adminsActifs=_depotUtilisateurs.CompterAdminsActifs(); }
        catch(Exception ex) { Journal.Erreur("Comptage des administrateurs actifs impossible",ex); return new(false,"Une erreur est survenue lors de l’accès aux données. Consultez le journal pour le détail."); }
        var evaluation=ReglesUtilisateurs.Evaluer(cible,courant,adminsActifs);
        if(!actif && !evaluation.PeutDesactiver) return new(false,evaluation.RaisonDesactiver??ReglesUtilisateurs.RaisonDernierAdmin);
        ResultatChangementAdmin resultat;
        try { resultat=_depotUtilisateurs.ChangerEtat(id,actif,courant.Id); }
        catch(Exception ex) { Journal.Erreur("Modification de l'état du compte impossible",ex); return new(false,"Une erreur est survenue lors de l’accès aux données. Consultez le journal pour le détail."); }
        ResultatUtilisateurs<bool> reponse=resultat switch { ResultatChangementAdmin.Ok=>new(true,actif?"Compte réactivé.":"Compte désactivé.",true), ResultatChangementAdmin.DernierAdmin=>new(false,ReglesUtilisateurs.RaisonDernierAdmin), _=>new(false,"Utilisateur introuvable.") };
        if(reponse.Succes) Journal.Info($"Compte {(actif?"réactivé":"désactivé")} '{_depotUtilisateurs.ObtenirParId(id)?.Login}' par '{courant.Login}'.");
        return reponse;
    }

    public ResultatUtilisateurs<string> ReinitialiserMotDePasse(int id, Func<int,int>? alea=null)
    {
        if (!Autoriser()) return Refus<string>();
        var courant=_contexte.UtilisateurCourant;
        if (courant is null) return new(false,"Vous devez être connecté.");
        if (courant.Id==id) return new(false,ReglesUtilisateurs.RaisonMotDePassePropre);
        try
        {
            var cible=_depotUtilisateurs.ObtenirParId(id);
            if(cible is null) return new(false,"Utilisateur introuvable.");
            var temporaire=GenerateurMotDePasse.Generer(12,alea);
            _depotUtilisateurs.ReinitialiserMotDePasse(id,MotDePasseHelper.Hacher(temporaire));
            Journal.Info($"Réinitialisation du mot de passe de '{cible.Login}' par '{courant.Login}'.");
            return new(true,"Mot de passe temporaire généré.",temporaire);
        }
        catch(Exception ex) { Journal.Erreur("Réinitialisation du mot de passe utilisateur impossible",ex); return new(false,"Une erreur est survenue lors de l’accès aux données. Consultez le journal pour le détail."); }
    }

    private ResultatUtilisateurs<bool> ReinitialiserMotDePasseAvecValeur(int id,string nouveauMotDePasse)
    {
        if(!Autoriser()) return Refus<bool>();
        var courant=_contexte.UtilisateurCourant;
        if(courant is null) return new(false,"Vous devez être connecté.");
        if(courant.Id==id) return new(false,ReglesUtilisateurs.RaisonMotDePassePropre);
        if(RegleMotDePasse.Valider(nouveauMotDePasse) is { } message) return new(false,message,ErreursChamps:new Dictionary<string,string>{{"MotDePasse",message}});
        try { var cible=_depotUtilisateurs.ObtenirParId(id); if(cible is null)return new(false,"Utilisateur introuvable."); _depotUtilisateurs.ReinitialiserMotDePasse(id,MotDePasseHelper.Hacher(nouveauMotDePasse)); Journal.Info($"Réinitialisation du mot de passe de '{cible.Login}' par '{courant.Login}'."); return new(true,"Mot de passe temporaire enregistré.",true); }
        catch(Exception ex){Journal.Erreur("Réinitialisation du mot de passe utilisateur impossible",ex);return new(false,"Une erreur est survenue lors de l’accès aux données. Consultez le journal pour le détail.");}
    }

    private bool Autoriser()=>_contexte.UtilisateurCourant is not null && _peutGererUtilisateurs();
    private static ResultatUtilisateurs<T> Refus<T>()=>new(false,"Accès refusé");
    private static UtilisateurListeItem Projection(Utilisateur u)=>new(){Id=u.Id,Nom=u.Nom,Login=u.Login,Role=u.Role,Actif=u.Actif,DoitChangerMotDePasse=u.DoitChangerMotDePasse,CreeLe=u.CreeLe};
    private static Dictionary<string,string> Valider(string nom,string login,string? motDePasse)
    {
        var e=new Dictionary<string,string>();
        if(string.IsNullOrWhiteSpace(nom) || nom.Trim().Length<2 || nom.Trim().Length>100) e["Nom"]="Le nom doit contenir entre 2 et 100 caractères.";
        var identifiant=login.Trim();
        if(identifiant.Length<3 || identifiant.Length>30 || identifiant.Any(c=>!char.IsLetterOrDigit(c) && c is not '.' and not '-' and not '_')) e["Login"]="L'identifiant doit contenir de 3 à 30 lettres, chiffres, points, tirets ou tirets bas.";
        if(motDePasse is not null && RegleMotDePasse.Valider(motDePasse) is { } m) e["MotDePasse"]=m;
        return e;
    }
    private string courantLogin()=>_contexte.UtilisateurCourant?.Login??"inconnu";
}
