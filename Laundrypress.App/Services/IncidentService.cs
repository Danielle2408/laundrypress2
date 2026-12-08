using Laundrypress.App.Data;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;

namespace Laundrypress.App.Services;

/// <summary>Valide les opérations incident et transforme les erreurs de dépôt en résultats écran.</summary>
public sealed class IncidentService
{
    private const string MessageBase = "Une erreur est survenue lors de l’accès aux données. Consultez le journal pour le détail.";
    private readonly IIncidentRepository _incidents;
    private readonly ICommandeRepository _commandes;
    private readonly IParametresService _parametres;
    private readonly IContexteUtilisateur _contexte;
    private readonly Func<bool> _autorisation;

    public IncidentService(IIncidentRepository incidents, ICommandeRepository commandes,
        IParametresService parametres, IContexteUtilisateur contexte, Func<bool> autorisation)
    {
        _incidents = incidents ?? throw new ArgumentNullException(nameof(incidents));
        _commandes = commandes ?? throw new ArgumentNullException(nameof(commandes));
        _parametres = parametres ?? throw new ArgumentNullException(nameof(parametres));
        _contexte = contexte ?? throw new ArgumentNullException(nameof(contexte));
        _autorisation = autorisation ?? throw new ArgumentNullException(nameof(autorisation));
    }

    public async Task<ResultatOperation<CommandeListeItem>> RechercherCommandeAsync(string saisieTicket)
    {
        if (!Autorise()) return Echec<CommandeListeItem>("Accès refusé");
        var ticket = TicketHelper.Normaliser(saisieTicket);
        if (ticket is null) return Echec<CommandeListeItem>("Format de ticket invalide (exemple : PR-20261128-0003)");
        try
        {
            var commande = await Task.Run(() => _commandes.ObtenirParTicket(ticket));
            if (commande is null) return Echec<CommandeListeItem>("Ticket introuvable");
            var ligne = await Task.Run(() => _commandes.Rechercher(ticket, null, false, 300)
                .FirstOrDefault(c => string.Equals(c.NumeroTicket, ticket, StringComparison.OrdinalIgnoreCase)));
            return ligne is null ? Echec<CommandeListeItem>("Ticket introuvable") : new(true, "Commande trouvée", ligne);
        }
        catch (Exception ex) { return Erreur<CommandeListeItem>("Impossible de rechercher la commande", ex); }
    }

    public async Task<ResultatOperation<int>> DeclarerAsync(int commandeId, TypeIncident type, string description)
    {
        if (!Autorise()) return Echec<int>("Accès refusé");
        var utilisateur = _contexte.UtilisateurCourant;
        if (utilisateur is null) return Echec<int>("Vous devez être connecté pour déclarer un incident");
        if (!Enum.IsDefined(type)) return Echec<int>("Type d'incident invalide");
        var texte = description?.Trim() ?? string.Empty;
        if (texte.Length == 0) return Echec<int>("Décrivez l'incident (5 caractères au moins)");
        if (texte.Length < 5) return Echec<int>("Décrivez l'incident (5 caractères au moins)");
        if (texte.Length > 500) return Echec<int>("500 caractères maximum");
        try
        {
            if (await Task.Run(() => _commandes.ObtenirParId(commandeId)) is null)
                return Echec<int>("Commande introuvable");
            var id = await Task.Run(() => _incidents.Declarer(new Incident
            {
                CommandeId = commandeId, Type = type, Description = texte, UtilisateurId = utilisateur.Id
            }));
            return new(true, "Incident déclaré", id);
        }
        catch (Exception ex) { return Erreur<int>("Impossible de déclarer l'incident", ex); }
    }

    public async Task<ResultatOperation> ResoudreAsync(int incidentId, string resolution)
    {
        if (!Autorise()) return new(false, "Accès refusé");
        var utilisateur = _contexte.UtilisateurCourant;
        if (utilisateur?.Role is not (RoleUtilisateur.Admin or RoleUtilisateur.Caissier))
            return new(false, "Seuls un administrateur ou un caissier peuvent résoudre un incident");
        var texte = resolution?.Trim() ?? string.Empty;
        if (texte.Length < 3) return new(false, "La résolution doit contenir au moins 3 caractères");
        if (texte.Length > 500) return new(false, "500 caractères maximum");
        try
        {
            var incident = await Task.Run(() => _incidents.ObtenirParId(incidentId));
            if (incident is null) return new(false, "Incident introuvable");
            if (incident.Resolu) return new(false, "Cet incident est déjà résolu");
            var modifie = await Task.Run(() => _incidents.Resoudre(incidentId, texte, utilisateur.Id));
            return modifie
                ? new(true, "Incident résolu")
                : new(false, "Cet incident vient d'être résolu par quelqu'un d'autre. Actualisez la liste.");
        }
        catch (Exception ex) { return Erreur("Impossible de résoudre l'incident", ex); }
    }

    public Task<ResultatOperation<List<IncidentDetail>>> ObtenirTousAsync(bool seulementOuverts, string? texte) =>
        LireAsync("Impossible de charger les incidents", () => _incidents.ObtenirTous(seulementOuverts, TicketHelper.Normaliser(texte) ?? texte));

    public Task<ResultatOperation<IncidentDetail?>> ObtenirDetailAsync(int id) =>
        LireAsync("Impossible de charger le détail de l'incident", () => _incidents.ObtenirParId(id));

    public Task<ResultatOperation<List<CommandeAbandonnee>>> ObtenirAbandonneesAsync()
    {
        return LireAsync("Impossible de charger les commandes abandonnées", () =>
            _incidents.ObtenirCommandesAbandonnees(_parametres.Courants.JoursAbandon));
    }

    public async Task<ResultatOperation<(int Ouverts, int Resolus, int Abandonnees)>> CompterAsync()
    {
        try
        {
            var jours = _parametres.Courants.JoursAbandon;
            var comptes = await Task.Run(() => (
                Ouverts: _incidents.CompterOuverts(),
                Resolus: _incidents.CompterResolus(),
                Abandonnees: _incidents.CompterAbandonnees(jours)));
            return new(true, "Compteurs chargés", comptes);
        }
        catch (Exception ex)
        {
            Journal.Erreur("Impossible de compter les incidents et commandes abandonnées", ex);
            return new(false, MessageBase, default);
        }
    }

    private async Task<ResultatOperation<T>> LireAsync<T>(string contexte, Func<T> lecture)
    {
        if (!Autorise()) return Echec<T>("Accès refusé");
        try { return new(true, "Données chargées", await Task.Run(lecture)); }
        catch (Exception ex) { return Erreur<T>(contexte, ex); }
    }

    private bool Autorise()
    {
        try { return _autorisation(); }
        catch { return false; }
    }

    private static ResultatOperation<T> Echec<T>(string message) => new(false, message, default);

    private static ResultatOperation<T> Erreur<T>(string contexte, Exception ex)
    {
        Journal.Erreur(contexte, ex);
        return Echec<T>(MessageBase);
    }

    private static ResultatOperation Erreur(string contexte, Exception ex)
    {
        Journal.Erreur(contexte, ex);
        return new(false, MessageBase);
    }
}
