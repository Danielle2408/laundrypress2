using System.Data.Common;
using Laundrypress.App.Data;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;

namespace Laundrypress.App.Services;

public sealed class PaiementService
{
    private const string MessageBase = "Une erreur est survenue lors de l’accès aux données. Consultez le journal pour le détail.";
    private readonly IPaiementRepository _paiements;
    private readonly ICommandeRepository _commandes;
    private readonly IParametresService _parametres;
    private readonly IContexteUtilisateur _contexte;
    private readonly Func<bool> _autorisation;
    private readonly Func<DateTime> _horloge;

    public PaiementService(IPaiementRepository paiements, ICommandeRepository commandes,
        IParametresService parametres, IContexteUtilisateur contexteUtilisateur,
        Func<bool> autorisation, Func<DateTime>? horloge = null)
    {
        _paiements = paiements ?? throw new ArgumentNullException(nameof(paiements));
        _commandes = commandes ?? throw new ArgumentNullException(nameof(commandes));
        _parametres = parametres ?? throw new ArgumentNullException(nameof(parametres));
        _contexte = contexteUtilisateur ?? throw new ArgumentNullException(nameof(contexteUtilisateur));
        _autorisation = autorisation ?? throw new ArgumentNullException(nameof(autorisation));
        _horloge = horloge ?? (() => DateTime.Now);
    }

    /// <summary>Vérifie qu'un montant est un entier strictement positif qui ne dépasse pas le reste à payer.</summary>
    public ResultatOperation ValiderMontant(decimal montant, decimal resteAPayer)
    {
        if (montant <= 0) return new(false, "Le montant doit être supérieur à zéro");
        if (decimal.Truncate(montant) != montant) return new(false, "Saisissez un montant entier");
        if (montant > resteAPayer)
            return new(false, $"Le montant dépasse le reste à payer ({MonnaieHelper.Formater(resteAPayer, _parametres.Courants.Devise)})");
        return new(true, string.Empty);
    }

    public async Task<ResultatPaiement> EnregistrerAsync(int commandeId, decimal montant, ModePaiement mode)
    {
        try
        {
            if (!_autorisation()) return new(false, "Accès refusé");
            var utilisateur = _contexte.UtilisateurCourant;
            if (utilisateur is null) return new(false, "Vous devez être connecté pour enregistrer un paiement.");
            if (!Enum.IsDefined(mode)) return new(false, "Mode de paiement invalide");
            var commande = await Task.Run(() => _commandes.ObtenirParId(commandeId));
            if (commande is null) return new(false, "Commande introuvable");
            if (commande.Statut == StatutCommande.Annule) return new(false, "Commande annulée : paiement impossible");
            var reste = commande.ResteAPayer;
            if (commande.Statut == StatutCommande.Retire || reste <= 0) return new(false, "Cette commande est déjà soldée");
            var validation = ValiderMontant(montant, reste);
            if (!validation.Succes) return new(false, validation.Message);
            var enregistre = await Task.Run(() => _paiements.Enregistrer(new Paiement
            {
                CommandeId = commandeId, Montant = montant, Mode = mode,
                DatePaiement = _horloge(), UtilisateurId = utilisateur.Id
            }));
            if (enregistre is null) return new(false, "Le reste à payer a changé entre-temps. Actualisez la commande.");
            return new(true, "Paiement enregistré", enregistre.PaiementId, enregistre.NouveauMontantPaye,
                Math.Max(0m, commande.MontantTotal - enregistre.NouveauMontantPaye));
        }
        catch (Exception ex)
        {
            Journal.Erreur($"Impossible d'enregistrer le paiement de la commande #{commandeId}", ex);
            return new(false, MessageBase);
        }
    }

    public async Task<ResultatOperation<List<PaiementDetail>>> ObtenirPaiementsAsync(int commandeId)
    {
        try
        {
            if (!_autorisation()) return new(false, "Accès refusé", []);
            return new(true, string.Empty, await Task.Run(() => _paiements.ObtenirParCommande(commandeId)));
        }
        catch (Exception ex) { Journal.Erreur($"Impossible de charger les paiements de la commande #{commandeId}", ex); return new(false, MessageBase, []); }
    }

    public async Task<ResultatOperation<PaiementDetail?>> ObtenirParIdAsync(int paiementId)
    {
        try
        {
            if (!_autorisation()) return new(false, "Accès refusé", null);
            var paiement = await Task.Run(() => _paiements.ObtenirParId(paiementId));
            return paiement is null ? new(false, "Paiement introuvable", null) : new(true, string.Empty, paiement);
        }
        catch (Exception ex) { Journal.Erreur($"Impossible de charger le paiement #{paiementId}", ex); return new(false, MessageBase, null); }
    }

    public async Task<ResultatOperation<List<PaiementDetail>>> ObtenirParJourAsync(DateTime jour)
    {
        try
        {
            if (!_autorisation()) return new(false, "Accès refusé", []);
            return new(true, string.Empty, await Task.Run(() => _paiements.ObtenirParJour(jour)));
        }
        catch (Exception ex) { Journal.Erreur($"Impossible de charger les paiements du {jour:yyyy-MM-dd}", ex); return new(false, MessageBase, []); }
    }

    public async Task<ResultatOperation<List<CommandeListeItem>>> ObtenirCommandesImpayeesAsync()
    {
        try
        {
            if (!_autorisation()) return new(false, "Accès refusé", []);
            return new(true, string.Empty, await Task.Run(_paiements.ObtenirCommandesImpayees));
        }
        catch (Exception ex) { Journal.Erreur("Impossible de charger les commandes impayées", ex); return new(false, MessageBase, []); }
    }
}
