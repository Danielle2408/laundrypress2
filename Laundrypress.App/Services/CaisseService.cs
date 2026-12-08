using Laundrypress.App.Data;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;

namespace Laundrypress.App.Services;

public sealed class CaisseService
{
    private const string MessageBase = "Une erreur est survenue lors de l’accès aux données. Consultez le journal pour le détail.";
    private const string MessageEcriture = "Impossible d'écrire le fichier : fermez-le s'il est ouvert dans un autre programme";
    private readonly IPaiementRepository _paiements;
    private readonly IParametresService _parametres;
    private readonly Func<bool> _autorisation;
    private readonly Func<DateTime> _horloge;

    public CaisseService(IPaiementRepository paiements, IParametresService parametres,
        Func<bool> autorisation, Func<DateTime>? horloge = null)
    {
        _paiements = paiements ?? throw new ArgumentNullException(nameof(paiements));
        _parametres = parametres ?? throw new ArgumentNullException(nameof(parametres));
        _autorisation = autorisation ?? throw new ArgumentNullException(nameof(autorisation));
        _horloge = horloge ?? (() => DateTime.Now);
    }

    public async Task<ResultatOperation<ResumeJournee>> ObtenirResumeJourneeAsync(DateTime jour)
    {
        if (!Autorise()) return new(false, "Accès refusé");
        try
        {
            jour = NavigationDate.Limiter(jour, _horloge());
            var paiements = await Task.Run(() => _paiements.ObtenirParJour(jour));
            return new(true, string.Empty, ResumeJournee.Calculer(jour, paiements));
        }
        catch (Exception ex)
        {
            Journal.Erreur($"Impossible de charger le résumé de caisse du {jour:yyyy-MM-dd}", ex);
            return new(false, MessageBase);
        }
    }

    public async Task<ResultatOperation<JourneeCaisse>> ObtenirJourneeAsync(DateTime jour)
    {
        if (!Autorise()) return new(false, "Accès refusé");
        try
        {
            jour = NavigationDate.Limiter(jour, _horloge());
            // Une même lecture alimente la liste et ses totaux pour éviter tout écart d'affichage.
            var paiements = await Task.Run(() => _paiements.ObtenirParJour(jour));
            var tries = paiements.OrderBy(p => p.DatePaiement).ThenBy(p => p.Id).ToArray();
            return new(true, string.Empty, new JourneeCaisse(ResumeJournee.Calculer(jour, tries), tries));
        }
        catch (Exception ex)
        {
            Journal.Erreur($"Impossible de charger la journée de caisse du {jour:yyyy-MM-dd}", ex);
            return new(false, MessageBase);
        }
    }

    public async Task<ResultatOperation<ImpayesCaisse>> ObtenirImpayesAsync()
    {
        if (!Autorise()) return new(false, "Accès refusé");
        try
        {
            var commandes = await Task.Run(_paiements.ObtenirCommandesImpayees);
            var aujourdHui = _horloge();
            var impayees = commandes.Where(c => c.Statut != StatutCommande.Annule && c.ResteAPayer > 0m)
                .OrderBy(c => c.DatePrevue).ThenBy(c => c.Id).ToArray();
            var resultat = new ImpayesCaisse(impayees, impayees.Sum(c => c.ResteAPayer), impayees.Length,
                impayees.Count(c => c.EstEnRetardLe(aujourdHui)));
            return new(true, string.Empty, resultat);
        }
        catch (Exception ex)
        {
            Journal.Erreur("Impossible de charger les commandes impayées de la caisse", ex);
            return new(false, MessageBase);
        }
    }

    public async Task<ResultatOperation> ExporterCsvAsync(DateTime jour, string chemin)
    {
        var resultat = await ObtenirJourneeAsync(jour);
        if (!resultat.Succes || resultat.Valeur is null) return new(false, resultat.Message);
        try
        {
            var contenu = ExportCsvHelper.Construire(resultat.Valeur.Paiements, _parametres.Courants.Devise);
            await Task.Run(() => ExportCsvHelper.Ecrire(chemin, contenu));
            return new(true, "Export CSV enregistré");
        }
        catch (Exception ex)
        {
            Journal.Erreur($"Impossible d'écrire l'export de caisse du {jour:yyyy-MM-dd}", ex);
            return new(false, MessageEcriture);
        }
    }

    public async Task<ResultatOperation> ExporterImpayesCsvAsync(string chemin)
    {
        var resultat = await ObtenirImpayesAsync();
        if (!resultat.Succes || resultat.Valeur is null) return new(false, resultat.Message);
        try
        {
            var contenu = ExportCsvHelper.ConstruireImpayes(resultat.Valeur.Commandes, _parametres.Courants.Devise);
            await Task.Run(() => ExportCsvHelper.Ecrire(chemin, contenu));
            return new(true, "Export CSV des impayés enregistré");
        }
        catch (Exception ex)
        {
            Journal.Erreur("Impossible d'écrire l'export des impayés de caisse", ex);
            return new(false, MessageEcriture);
        }
    }

    private bool Autorise()
    {
        try { return _autorisation(); }
        catch (Exception ex) { Journal.Erreur("Échec de la vérification des droits de la caisse", ex); return false; }
    }
}
