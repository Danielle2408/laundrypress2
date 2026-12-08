using Laundrypress.App.Data;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;

namespace Laundrypress.App.Services;

public sealed class RetraitService
{
    private const string MessageBase = "Une erreur est survenue lors de l’accès aux données. Consultez le journal pour le détail.";
    private readonly ICommandeRepository _commandes;
    private readonly IFideliteService _fidelite;
    private readonly IFabriqueUniteDeTravail _unites;
    private readonly IParametresService _parametres;
    private readonly IContexteUtilisateur _contexte;
    private readonly Func<DateTime> _horloge;
    private readonly Func<int, Task<ResultatOperation<DetailCommande?>>> _chargerDetail;

    public RetraitService(ICommandeRepository commandes, IFideliteService fidelite,
        IFabriqueUniteDeTravail unites, IParametresService parametres,
        IContexteUtilisateur contexteUtilisateur, Func<DateTime>? horloge = null,
        Func<int, Task<ResultatOperation<DetailCommande?>>>? chargerDetail = null)
    {
        _commandes = commandes ?? throw new ArgumentNullException(nameof(commandes));
        _fidelite = fidelite ?? throw new ArgumentNullException(nameof(fidelite));
        _unites = unites ?? throw new ArgumentNullException(nameof(unites));
        _parametres = parametres ?? throw new ArgumentNullException(nameof(parametres));
        _contexte = contexteUtilisateur ?? throw new ArgumentNullException(nameof(contexteUtilisateur));
        _horloge = horloge ?? (() => DateTime.Now);
        _chargerDetail = chargerDetail ?? (id => App.Commandes.ObtenirDetailAsync(id));
    }

    public async Task<ResultatRetrait> RetirerAsync(int commandeId)
    {
        try
        {
            var commande = await Task.Run(() => _commandes.ObtenirParId(commandeId));
            if (commande is null) return new(false, "Commande introuvable");
            var utilisateur = _contexte.UtilisateurCourant;
            var evaluation = RegleRetrait.Evaluer(commande.Statut, commande.ResteAPayer,
                commande.DateRetrait, utilisateur?.Role, _parametres.Courants.Devise);
            if (!evaluation.Autorise) return new(false, evaluation.Message ?? "Retrait refusé");
            if (utilisateur is null) return new(false, "Accès refusé");

            await using var unite = await _unites.DemarrerAsync();
            var date = _horloge();
            var modifie = await Task.Run(() => _commandes.ChangerStatut(commandeId, StatutCommande.Pret,
                StatutCommande.Retire, utilisateur.Id, null, date, unite.Transaction));
            if (!modifie)
            {
                await unite.RollbackAsync();
                return new(false, "Cette commande vient d'être modifiée par quelqu'un d'autre. Actualisez.");
            }
            var points = await Task.Run(() => _fidelite.AjouterPointsPourRetrait(
                commande.ClientId, commande.MontantTotal, unite.Transaction));
            if (!points.Succes)
            {
                await unite.RollbackAsync();
                return new(false, points.Message);
            }
            await unite.CommitAsync();
            return new(true, "Linge remis", points.PointsGagnes, points.NouveauSoldePoints);
        }
        catch (Exception ex)
        {
            Journal.Erreur($"Impossible de retirer la commande #{commandeId}", ex);
            return new(false, MessageBase);
        }
    }

    public async Task<ResultatOperation<DetailCommande?>> ObtenirPourRetraitAsync(string saisieTicket)
    {
        var ticket = TicketHelper.Normaliser(saisieTicket);
        if (ticket is null)
            return new(false, "Format de ticket invalide (exemple : PR-20261128-0003)", null);
        try
        {
            var commande = await Task.Run(() => _commandes.ObtenirParTicket(ticket));
            if (commande is null) return new(false, "Ticket introuvable", null);
            return await _chargerDetail(commande.Id);
        }
        catch (Exception ex)
        {
            Journal.Erreur("Impossible de rechercher le ticket pour retrait", ex);
            return new(false, MessageBase, null);
        }
    }
}
