using Laundrypress.App.Data;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;

namespace Laundrypress.App.Services;

/// <summary>
/// Résultat d'une recherche paginée de commandes incluant le total réel correspondant aux filtres.
/// </summary>
public record ResultatRechercheCommandes(
    bool Succes,
    string Message,
    List<CommandeListeItem> Commandes,
    int Total)
    : ResultatOperation(Succes, Message);

/// <summary>
/// Orchestre le cycle de vie métier des commandes (règles 4.1 à 4.4) :
/// calcul des prix, échéances, numérotation des tickets, création sécurisée,
/// transitions de statut contrôlées par rôle et annulation.
/// </summary>
public class CommandeService
{
    private const string MessageBaseInjoignable = "Une erreur est survenue lors de l’accès aux données. Consultez le journal pour le détail.";
    private const int EssaisMaxTicket = 5;
    private const int QuantiteMin = 1;
    private const int QuantiteMax = 999;

    private readonly ICommandeRepository _depot;
    private readonly IClientRepository _clientDepot;
    private readonly ITarifLecture _tarifLecture;
    private readonly IParametresService _parametres;
    private readonly IContexteUtilisateur _contexteUtilisateur;
    private readonly IFideliteService _fidelite;
    private readonly IFabriqueUniteDeTravail _unitesDeTravail;
    private readonly Func<DateTime> _horloge;

    public CommandeService(
        ICommandeRepository depot,
        IClientRepository clientDepot,
        ITarifLecture tarifLecture,
        IParametresService parametres,
        IContexteUtilisateur contexteUtilisateur,
        IFideliteService fidelite,
        IFabriqueUniteDeTravail unitesDeTravail,
        Func<DateTime>? horloge = null)
    {
        _depot = depot ?? throw new ArgumentNullException(nameof(depot));
        _clientDepot = clientDepot ?? throw new ArgumentNullException(nameof(clientDepot));
        _tarifLecture = tarifLecture ?? throw new ArgumentNullException(nameof(tarifLecture));
        _parametres = parametres ?? throw new ArgumentNullException(nameof(parametres));
        _contexteUtilisateur = contexteUtilisateur ?? throw new ArgumentNullException(nameof(contexteUtilisateur));
        _fidelite = fidelite ?? throw new ArgumentNullException(nameof(fidelite));
        _unitesDeTravail = unitesDeTravail ?? throw new ArgumentNullException(nameof(unitesDeTravail));
        _horloge = horloge ?? (() => DateTime.Now);
    }

    // ==================== RÈGLES PURES (TESTABLES SANS BASE) ====================

    /// <summary>
    /// Calcule le brut et le total net d'une commande (règle 4.2) :
    /// somme des quantité × prix, majoration d'urgence éventuelle, puis remise éventuelle,
    /// avec un UNIQUE arrondi commercial vers l'entier le plus proche à la fin.
    /// </summary>
    public DetailPrix CalculerDetail(
        IEnumerable<(int quantite, decimal prixUnitaire)> lignes,
        bool urgent,
        decimal remisePourcent)
    {
        ArgumentNullException.ThrowIfNull(lignes);

        decimal brut = 0m;
        foreach (var (quantite, prixUnitaire) in lignes)
            brut += quantite * prixUnitaire;

        var montant = brut;

        if (urgent)
        {
            var supplement = _parametres.Courants.SupplementUrgencePourcent;
            montant *= 1m + supplement / 100m;
        }

        if (remisePourcent > 0m)
            montant *= 1m - remisePourcent / 100m;

        // Arrondi commercial (AwayFromZero) et non bancaire, appliqué une seule fois
        // après majoration et remise pour éviter tout cumul d'erreurs d'arrondi.
        var total = Math.Round(montant, 0, MidpointRounding.AwayFromZero);
        return new DetailPrix(brut, total);
    }

    /// <summary>
    /// Calcule la date prévue de retrait selon le mode urgent ou standard (règle 4.3).
    /// </summary>
    public DateTime CalculerDatePrevue(DateTime dateDepot, bool urgent)
    {
        var parametres = _parametres.Courants;
        var delaiJours = urgent ? parametres.DelaiUrgenceJours : parametres.DelaiStandardJours;

        // L'échéance est fixée à 23:59:59 du jour prévu : ainsi, une commande promise pour
        // le jour J n'est considérée « en retard » qu'à partir du lendemain (00:00:00 de J+1),
        // qu'elle ait été déposée le matin ou juste avant minuit.
        return dateDepot.Date.AddDays(delaiJours).AddHours(23).AddMinutes(59).AddSeconds(59);
    }

    /// <summary>
    /// Vérifie si le passage d'un statut à un autre est autorisé pour un rôle donné (règle 4.4).
    /// </summary>
    public static bool TransitionAutorisee(StatutCommande ancien, StatutCommande nouveau, RoleUtilisateur role)
    {
        return (ancien, nouveau) switch
        {
            (StatutCommande.Recu, StatutCommande.EnTraitement)
                or (StatutCommande.EnTraitement, StatutCommande.Pret)
                => role is RoleUtilisateur.Admin or RoleUtilisateur.Caissier or RoleUtilisateur.Operateur,

            (StatutCommande.Pret, StatutCommande.Retire)
                or (StatutCommande.Recu, StatutCommande.Annule)
                or (StatutCommande.EnTraitement, StatutCommande.Annule)
                or (StatutCommande.Pret, StatutCommande.Annule)
                => role is RoleUtilisateur.Admin or RoleUtilisateur.Caissier,

            // Relavage : seul un administrateur peut renvoyer une commande déjà prête en traitement
            (StatutCommande.Pret, StatutCommande.EnTraitement)
                => role == RoleUtilisateur.Admin,

            _ => false
        };
    }

    // ==================== OPÉRATIONS MÉTIER ASYNCHRONES ====================

    /// <summary>
    /// Génère le prochain numéro de ticket au format PR-AAAAMMJJ-NNNN pour une date donnée (règle 4.1).
    /// </summary>
    public async Task<string> GenererNumeroTicketAsync(DateTime date)
    {
        var dernier = await Task.Run(() => _depot.ObtenirDernierNumeroTicket(date));
        return $"PR-{date:yyyyMMdd}-{dernier + 1:D4}";
    }

    /// <summary>
    /// Valide une demande de dépôt, relit les tarifs officiels côté serveur,
    /// attribue un numéro de ticket unique (avec reprise en cas de collision simultanée)
    /// et enregistre commande, lignes et historique initial dans une transaction.
    /// </summary>
    public async Task<ResultatCreation> CreerAsync(NouvelleCommande demande)
    {
        ArgumentNullException.ThrowIfNull(demande);

        var utilisateur = _contexteUtilisateur.UtilisateurCourant;
        if (utilisateur is null)
            return new ResultatCreation(false, "Vous devez être connecté pour créer une commande.");

        if (demande.Lignes is null || demande.Lignes.Count == 0)
            return new ResultatCreation(false, "La commande doit contenir au moins un article.");

        foreach (var ligne in demande.Lignes)
        {
            if (ligne.Quantite < QuantiteMin || ligne.Quantite > QuantiteMax)
            {
                return new ResultatCreation(
                    false,
                    $"La quantité de chaque article doit être comprise entre {QuantiteMin} et {QuantiteMax}.");
            }
        }

        try
        {
            var client = await Task.Run(() => _clientDepot.ObtenirParId(demande.ClientId));
            if (client is null)
                return new ResultatCreation(false, "Client introuvable.");

            decimal remisePourcent;
            if (demande.UtiliserPointsFidelite)
            {
                // On valide l'éligibilité avant d'ouvrir une transaction ou d'insérer la moindre donnée.
                if (!_fidelite.PeutUtiliserRemise(client.PointsFidelite))
                    return new ResultatCreation(false, "Ce client n'a pas assez de points pour la remise de fidélité");
                remisePourcent = _fidelite.ObtenirRemisePourcent(client.PointsFidelite);
            }
            else
            {
                if (demande.RemisePourcent > 0m && utilisateur.Role != RoleUtilisateur.Admin)
                    return new ResultatCreation(false, "La remise manuelle est réservée à l'administrateur");
                if (demande.RemisePourcent < 0m || demande.RemisePourcent > 100m)
                    return new ResultatCreation(false, "La remise doit être comprise entre 0 et 100 %.");
                remisePourcent = demande.RemisePourcent;
            }

            var (lignesCommande, erreurTarif) = await Task.Run(() => ConstruireLignesDepuisTarifs(demande.Lignes));
            if (erreurTarif is not null || lignesCommande is null)
                return new ResultatCreation(false, erreurTarif ?? "Ce service n'est pas proposé pour ce vêtement");

            var detailPrix = CalculerDetail(
                lignesCommande.Select(l => (l.Quantite, l.PrixUnitaire)),
                demande.Urgent,
                remisePourcent);

            var dateDepot = demande.DateDepot ?? _horloge();
            var datePrevue = CalculerDatePrevue(dateDepot, demande.Urgent);

            var commande = new Commande
            {
                ClientId = demande.ClientId,
                UtilisateurId = utilisateur.Id,
                DateDepot = dateDepot,
                DatePrevue = datePrevue,
                DateRetrait = null,
                Statut = StatutCommande.Recu,
                Urgent = demande.Urgent,
                RemisePourcent = remisePourcent,
                MontantTotal = detailPrix.Total,
                MontantPaye = 0m,
                Remarque = NettoyerTexte(demande.Remarque)
            };

            for (var essai = 1; essai <= EssaisMaxTicket; essai++)
            {
                // Une collision PostgreSQL invalide la transaction : chaque essai doit en posséder une neuve.
                await using var unite = await _unitesDeTravail.DemarrerAsync();
                string? ticket = null;
                try
                {
                    ticket = await GenererNumeroTicketAsync(dateDepot);
                    commande.NumeroTicket = ticket;
                    var id = await Task.Run(() => _depot.Creer(commande, lignesCommande, utilisateur.Id, unite.Transaction));

                    if (demande.UtiliserPointsFidelite)
                    {
                        var utilisation = await Task.Run(() => _fidelite.UtiliserPoints(demande.ClientId, unite.Transaction));
                        if (!utilisation.Succes)
                        {
                            await unite.RollbackAsync();
                            return new ResultatCreation(false, utilisation.Message);
                        }
                    }

                    await unite.CommitAsync();
                    return new ResultatCreation(
                        true,
                        "Commande enregistrée",
                        id,
                        ticket,
                        commande.MontantTotal,
                        commande.DatePrevue);
                }
                catch (TicketDejaExistantException) when (essai < EssaisMaxTicket)
                {
                    await unite.RollbackAsync();
                    Journal.Info($"Collision sur le ticket {ticket} (essai {essai}/{EssaisMaxTicket}), recalcul du numéro.");
                }
                catch (TicketDejaExistantException ex)
                {
                    await unite.RollbackAsync();
                    Journal.Erreur($"Échec d'attribution d'un ticket unique après {EssaisMaxTicket} essais", ex);
                    return new ResultatCreation(false, "Impossible d'attribuer un numéro de ticket unique. Veuillez réessayer.");
                }
            }

            return new ResultatCreation(false, "Impossible d'attribuer un numéro de ticket unique. Veuillez réessayer.");
        }
        catch (Exception ex)
        {
            Journal.Erreur("Impossible de créer la commande", ex);
            return new ResultatCreation(false, MessageBaseInjoignable);
        }
    }

    /// <summary>
    /// Fait évoluer le statut d'une commande en contrôlant le workflow et le rôle de l'utilisateur.
    /// Le passage à Retiré reste bloqué ici car il relève exclusivement du futur écran Retrait.
    /// </summary>
    public async Task<ResultatOperation> ChangerStatutAsync(
        int commandeId,
        StatutCommande nouveauStatut,
        string? commentaire = null)
    {
        var utilisateur = _contexteUtilisateur.UtilisateurCourant;
        if (utilisateur is null)
            return new ResultatOperation(false, "Vous devez être connecté pour modifier une commande.");

        try
        {
            var commande = await Task.Run(() => _depot.ObtenirParId(commandeId));
            if (commande is null)
                return new ResultatOperation(false, "Commande introuvable.");

            if (nouveauStatut == StatutCommande.Retire)
                return new ResultatOperation(false, "Le retrait se fait depuis l'écran Retrait");

            // Redirige toute annulation vers AnnulerAsync pour appliquer systématiquement
            // le contrôle de paiement (seul l'administrateur annule une commande payée).
            if (nouveauStatut == StatutCommande.Annule)
                return await AnnulerCommandeChargeeAsync(commande, utilisateur, commentaire);

            if (!TransitionAutorisee(commande.Statut, nouveauStatut, utilisateur.Role))
                return new ResultatOperation(false, "Cette transition n'est pas autorisée");

            var commentairePropre = NettoyerTexte(commentaire);
            var modifie = await Task.Run(() => _depot.ChangerStatut(
                commande.Id,
                commande.Statut,
                nouveauStatut,
                utilisateur.Id,
                commentairePropre,
                dateRetrait: null));

            if (!modifie)
                return new ResultatOperation(false, "Cette commande vient d'être modifiée par quelqu'un d'autre. Actualisez la liste.");

            return new ResultatOperation(true, $"Statut mis à jour : {nouveauStatut.Libelle()}");
        }
        catch (Exception ex)
        {
            Journal.Erreur($"Impossible de changer le statut de la commande #{commandeId}", ex);
            return new ResultatOperation(false, MessageBaseInjoignable);
        }
    }

    /// <summary>
    /// Annule une commande non encore retirée ni annulée, en réservant les commandes déjà payées à l'Admin.
    /// </summary>
    public async Task<ResultatOperation> AnnulerAsync(int commandeId, string? motif)
    {
        var utilisateur = _contexteUtilisateur.UtilisateurCourant;
        if (utilisateur is null)
            return new ResultatOperation(false, "Vous devez être connecté pour annuler une commande.");

        try
        {
            var commande = await Task.Run(() => _depot.ObtenirParId(commandeId));
            if (commande is null)
                return new ResultatOperation(false, "Commande introuvable.");

            return await AnnulerCommandeChargeeAsync(commande, utilisateur, motif);
        }
        catch (Exception ex)
        {
            Journal.Erreur($"Impossible d'annuler la commande #{commandeId}", ex);
            return new ResultatOperation(false, MessageBaseInjoignable);
        }
    }

    // ==================== LECTURES ====================

    public async Task<ResultatRechercheCommandes> RechercherAsync(
        string? texte,
        StatutCommande? statut = null,
        bool enRetardSeulement = false,
        int limite = 200)
    {
        try
        {
            var (commandes, total) = await Task.Run(() =>
            {
                var liste = _depot.Rechercher(texte, statut, enRetardSeulement, limite);
                var count = liste.Count < Math.Max(1, limite)
                    ? liste.Count
                    : _depot.CompterRecherche(texte, statut, enRetardSeulement);
                return (liste, count);
            });

            return new ResultatRechercheCommandes(true, string.Empty, commandes, total);
        }
        catch (Exception ex)
        {
            Journal.Erreur("Impossible de rechercher les commandes", ex);
            return new ResultatRechercheCommandes(false, MessageBaseInjoignable, [], 0);
        }
    }

    public async Task<ResultatOperation<Dictionary<StatutCommande, int>>> CompterParStatutAsync()
    {
        try
        {
            var comptes = await Task.Run(() => _depot.CompterParStatut());
            return new ResultatOperation<Dictionary<StatutCommande, int>>(true, string.Empty, comptes);
        }
        catch (Exception ex)
        {
            Journal.Erreur("Impossible de compter les commandes par statut", ex);
            return new ResultatOperation<Dictionary<StatutCommande, int>>(false, MessageBaseInjoignable, []);
        }
    }

    public async Task<ResultatOperation<DetailCommande?>> ObtenirDetailAsync(int id)
    {
        try
        {
            var detail = await Task.Run(() =>
            {
                var commande = _depot.ObtenirParId(id);
                if (commande is null)
                    return null;

                var client = _clientDepot.ObtenirParId(commande.ClientId);
                var lignes = _depot.ObtenirLignes(id);
                var historique = _depot.ObtenirHistorique(id);

                return new DetailCommande
                {
                    Commande = new CommandeListeItem
                    {
                        Id = commande.Id,
                        NumeroTicket = commande.NumeroTicket,
                        ClientId = commande.ClientId,
                        ClientNom = client?.Nom ?? "Client inconnu",
                        ClientTelephone = client?.Telephone ?? string.Empty,
                        DateDepot = commande.DateDepot,
                        DatePrevue = commande.DatePrevue,
                        DateRetrait = commande.DateRetrait,
                        Statut = commande.Statut,
                        Urgent = commande.Urgent,
                        RemisePourcent = commande.RemisePourcent,
                        MontantTotal = commande.MontantTotal,
                        MontantPaye = commande.MontantPaye
                    },
                    Remarque = commande.Remarque,
                    Lignes = lignes,
                    Historique = historique
                };
            });

            if (detail is null)
                return new ResultatOperation<DetailCommande?>(false, "Commande introuvable.", null);

            return new ResultatOperation<DetailCommande?>(true, string.Empty, detail);
        }
        catch (Exception ex)
        {
            Journal.Erreur($"Impossible de charger le détail de la commande #{id}", ex);
            return new ResultatOperation<DetailCommande?>(false, MessageBaseInjoignable, null);
        }
    }

    public async Task<ResultatOperation<List<CommandeListeItem>>> ObtenirEnRetardAsync()
    {
        try
        {
            var commandes = await Task.Run(() => _depot.ObtenirEnRetard());
            return new ResultatOperation<List<CommandeListeItem>>(true, string.Empty, commandes);
        }
        catch (Exception ex)
        {
            Journal.Erreur("Impossible de charger les commandes en retard", ex);
            return new ResultatOperation<List<CommandeListeItem>>(false, MessageBaseInjoignable, []);
        }
    }

    public async Task<ResultatOperation<List<CommandeListeItem>>> ObtenirEnCoursLesPlusAnciennesAsync(int limite=5)
    {
        if(_contexteUtilisateur.UtilisateurCourant is null)return new(false,"Vous devez être connecté.",null);
        try { var result=await Task.Run(()=>_depot.ObtenirEnCoursLesPlusAnciennes(Math.Clamp(limite,0,100)));return new(true,string.Empty,result); }
        catch(Exception ex){Journal.Erreur("Impossible de charger les commandes en cours les plus anciennes",ex);return new(false,MessageBaseInjoignable,null);}
    }

    // ==================== HELPERS PRIVÉS ====================

    private (List<LigneCommande>? Lignes, string? Erreur) ConstruireLignesDepuisTarifs(IEnumerable<NouvelleLigne> lignesSaisies)
    {
        var prixParCouple = new Dictionary<(int ServiceId, int TypeVetementId), decimal?>();
        var resultat = new List<LigneCommande>();

        foreach (var ligne in lignesSaisies)
        {
            var cle = (ligne.ServiceId, ligne.TypeVetementId);
            if (!prixParCouple.TryGetValue(cle, out var prixOfficiel))
            {
                // Lecture systématique dans le tarif officiel : tout prix venant de l'interface
                // est ignoré, et le tarif retenu est figé sur la ligne (règle 4.2).
                prixOfficiel = _tarifLecture.ObtenirPrixPourDepot(ligne.ServiceId, ligne.TypeVetementId);
                prixParCouple[cle] = prixOfficiel;
            }

            if (!prixOfficiel.HasValue)
                return (null, "Ce service n'est pas proposé pour ce vêtement");

            resultat.Add(new LigneCommande
            {
                TypeVetementId = ligne.TypeVetementId,
                ServiceId = ligne.ServiceId,
                Quantite = ligne.Quantite,
                PrixUnitaire = prixOfficiel.Value,
                LibellePersonnalise = NettoyerTexte(ligne.LibellePersonnalise),
                Couleur = NettoyerTexte(ligne.Couleur),
                Remarque = NettoyerTexte(ligne.Remarque),
                Photo = ligne.Photo
            });
        }

        return (resultat, null);
    }

    private async Task<ResultatOperation> AnnulerCommandeChargeeAsync(
        Commande commande,
        Utilisateur utilisateur,
        string? motif)
    {
        if (!TransitionAutorisee(commande.Statut, StatutCommande.Annule, utilisateur.Role))
            return new ResultatOperation(false, "Cette transition n'est pas autorisée");

        if (commande.MontantPaye > 0m && !_contexteUtilisateur.PeutAnnulerCommandePayee)
            return new ResultatOperation(false, "Seul un administrateur peut annuler une commande déjà payée");

        var commentaire = NettoyerTexte(motif);
        var modifie = await Task.Run(() => _depot.ChangerStatut(
            commande.Id,
            commande.Statut,
            StatutCommande.Annule,
            utilisateur.Id,
            commentaire,
            dateRetrait: null));

        if (!modifie)
            return new ResultatOperation(false, "Cette commande vient d'être modifiée par quelqu'un d'autre. Actualisez la liste.");

        return new ResultatOperation(true, "Commande annulée");
    }

    private static string? NettoyerTexte(string? valeur) =>
        string.IsNullOrWhiteSpace(valeur) ? null : valeur.Trim();
}
