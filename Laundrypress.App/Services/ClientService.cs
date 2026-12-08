using System.Text.RegularExpressions;
using Laundrypress.App.Data;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Npgsql;

namespace Laundrypress.App.Services;

/// <summary>
/// Résultat générique d'une opération métier retournant une valeur.
/// Hérite de ResultatOperation pour rester compatible partout où seul Succes / Message est lu.
/// </summary>
public record ResultatOperation<T>(bool Succes, string Message, T? Valeur = default)
    : ResultatOperation(Succes, Message);

/// <summary>
/// Résultat d'une création ou modification de client avec erreurs ciblées par nom de champ.
/// </summary>
public record ResultatClient(
    bool Succes,
    string Message,
    Client? Client = null,
    IReadOnlyDictionary<string, string>? ErreursChamps = null)
    : ResultatOperation(Succes, Message)
{
    private static readonly IReadOnlyDictionary<string, string> _erreursVides =
        new Dictionary<string, string>();

    public IReadOnlyDictionary<string, string> Erreurs => ErreursChamps ?? _erreursVides;
}

/// <summary>
/// Résultat d'une recherche paginée de clients incluant le nombre total réel correspondant au filtre.
/// </summary>
public record ResultatRechercheClients(
    bool Succes,
    string Message,
    List<Client> Clients,
    int Total)
    : ResultatOperation(Succes, Message);

/// <summary>
/// Règles métier de gestion des clients : autorisations, validation des champs,
/// normalisation des numéros de téléphone et protection contre les doublons et suppressions risquées.
/// </summary>
public partial class ClientService
{
    private const string MessageAccesRefuse = "Accès refusé";
    private const string MessageBaseInjoignable = "Une erreur est survenue lors de l’accès aux données. Consultez le journal pour le détail.";
    private const int LongueurMaxNom = 100;
    private const int LongueurMaxEmail = 150;
    private const int LongueurMaxAdresse = 250;

    private readonly IClientRepository _depot;
    private readonly Func<bool> _aAutorisation;

    public ClientService(IClientRepository depot, Func<bool> aAutorisation)
    {
        _depot = depot ?? throw new ArgumentNullException(nameof(depot));
        _aAutorisation = aAutorisation ?? throw new ArgumentNullException(nameof(aAutorisation));
    }

    /// <summary>
    /// Recherche les clients par nom ou téléphone (dans la limite indiquée),
    /// en retournant également le total réel pour avertir en cas de troncature.
    /// </summary>
    public ResultatRechercheClients Rechercher(string? texte, int limite = 200)
    {
        if (!_aAutorisation())
            return new ResultatRechercheClients(false, MessageAccesRefuse, [], 0);

        try
        {
            var clients = _depot.Rechercher(texte, limite);
            var total = clients.Count < Math.Max(1, limite)
                ? clients.Count
                : _depot.CompterClients(texte);

            return new ResultatRechercheClients(true, string.Empty, clients, total);
        }
        catch (Exception ex)
        {
            Journal.Erreur("Impossible de rechercher les clients", ex);
            return new ResultatRechercheClients(false, MessageBaseInjoignable, [], 0);
        }
    }

    public ResultatOperation<Client?> ObtenirParId(int id)
    {
        if (!_aAutorisation())
            return new ResultatOperation<Client?>(false, MessageAccesRefuse, null);

        try
        {
            var client = _depot.ObtenirParId(id);
            return new ResultatOperation<Client?>(true, string.Empty, client);
        }
        catch (Exception ex)
        {
            Journal.Erreur($"Impossible de charger le client #{id}", ex);
            return new ResultatOperation<Client?>(false, MessageBaseInjoignable, null);
        }
    }

    /// <summary>Retrouve un client à partir de n'importe quelle forme valide de son téléphone.</summary>
    public async Task<Client?> ObtenirParTelephoneAsync(string saisie)
    {
        if (!_aAutorisation()) return null;
        var telephone = TelephoneHelper.Normaliser(saisie);
        if (!telephone.Valide || string.IsNullOrWhiteSpace(telephone.Valeur)) return null;
        try
        {
            return await Task.Run(() => _depot.ObtenirParTelephone(telephone.Valeur)).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Journal.Erreur("Impossible de rechercher un client par téléphone", ex);
            return null;
        }
    }

    public ResultatOperation<List<Commande>> ObtenirHistorique(int clientId, int limite = 100)
    {
        if (!_aAutorisation())
            return new ResultatOperation<List<Commande>>(false, MessageAccesRefuse, []);

        try
        {
            var historique = _depot.ObtenirHistorique(clientId, limite);
            return new ResultatOperation<List<Commande>>(true, string.Empty, historique);
        }
        catch (Exception ex)
        {
            Journal.Erreur($"Impossible de charger l'historique du client #{clientId}", ex);
            return new ResultatOperation<List<Commande>>(false, MessageBaseInjoignable, []);
        }
    }

    /// <summary>
    /// Valide et enregistre un nouveau client. Méthode gardée simple et autonome
    /// afin d'être réutilisée directement par le formulaire rapide du module Dépôt.
    /// </summary>
    public ResultatClient Ajouter(Client client)
    {
        ArgumentNullException.ThrowIfNull(client);

        if (!_aAutorisation())
            return new ResultatClient(false, MessageAccesRefuse);

        var (clientNettoye, erreurs) = ValiderEtNormaliser(client);
        if (erreurs.Count > 0 || clientNettoye is null)
            return new ResultatClient(false, erreurs.Values.First(), null, erreurs);

        try
        {
            var existant = _depot.ObtenirParTelephone(clientNettoye.Telephone);
            if (existant is not null)
                return ConstruireErreurDoublonTelephone(existant.Nom);

            var id = _depot.Ajouter(clientNettoye);
            clientNettoye.Id = id;
            return new ResultatClient(true, "Client ajouté", clientNettoye);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            // Concurrence entre deux postes sur la contrainte UNIQUE : on retrouve le propriétaire
            return GererConflitDoublonConcurrent(clientNettoye.Telephone, ex);
        }
        catch (Exception ex)
        {
            Journal.Erreur("Impossible d'ajouter le client", ex);
            return new ResultatClient(false, MessageBaseInjoignable);
        }
    }

    public ResultatClient Modifier(Client client)
    {
        ArgumentNullException.ThrowIfNull(client);

        if (!_aAutorisation())
            return new ResultatClient(false, MessageAccesRefuse);

        var (clientNettoye, erreurs) = ValiderEtNormaliser(client);
        if (erreurs.Count > 0 || clientNettoye is null)
            return new ResultatClient(false, erreurs.Values.First(), null, erreurs);

        clientNettoye.Id = client.Id;
        clientNettoye.PointsFidelite = client.PointsFidelite;
        clientNettoye.CreeLe = client.CreeLe;

        try
        {
            // Garder son propre numéro est autorisé ; prendre celui d'un autre client est refusé
            var existant = _depot.ObtenirParTelephone(clientNettoye.Telephone);
            if (existant is not null && existant.Id != clientNettoye.Id)
                return ConstruireErreurDoublonTelephone(existant.Nom);

            _depot.Modifier(clientNettoye);
            return new ResultatClient(true, "Client modifié", clientNettoye);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return GererConflitDoublonConcurrent(clientNettoye.Telephone, ex);
        }
        catch (Exception ex)
        {
            Journal.Erreur($"Impossible de modifier le client #{client.Id}", ex);
            return new ResultatClient(false, MessageBaseInjoignable);
        }
    }

    public ResultatOperation Supprimer(int id)
    {
        if (!_aAutorisation())
            return new ResultatOperation(false, MessageAccesRefuse);

        try
        {
            // On bloque la suppression dès qu'une commande référence ce client
            // afin de préserver l'intégrité comptable et historique.
            var nbCommandes = _depot.CompterCommandes(id);
            if (nbCommandes > 0)
                return new ResultatOperation(false, $"Ce client a {nbCommandes} commande(s) : suppression impossible");

            _depot.Supprimer(id);
            return new ResultatOperation(true, "Client supprimé");
        }
        catch (Exception ex)
        {
            Journal.Erreur($"Impossible de supprimer le client #{id}", ex);
            return new ResultatOperation(false, MessageBaseInjoignable);
        }
    }

    public async Task<ResultatOperation> DefinirConsentementAsync(int clientId, bool accepte)
    {
        if (!_aAutorisation()) return new(false, MessageAccesRefuse);
        if (clientId <= 0) return new(false, "Client invalide.");
        try
        {
            await Task.Run(() => _depot.DefinirConsentementWhatsApp(clientId, accepte)).ConfigureAwait(false);
            return new(true, accepte ? "Consentement WhatsApp enregistré." : "Consentement WhatsApp retiré.");
        }
        catch (Exception ex)
        {
            Journal.Erreur("Impossible de modifier le consentement WhatsApp", ex);
            return new(false, ErreurBaseHelper.Message(ex));
        }
    }

    // ==================== VALIDATION & HELPERS ====================

    private static (Client? Nettoye, Dictionary<string, string> Erreurs) ValiderEtNormaliser(Client source)
    {
        var erreurs = new Dictionary<string, string>(StringComparer.Ordinal);

        var nomPropre = source.Nom?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(nomPropre))
            erreurs[nameof(Client.Nom)] = "Le nom du client est obligatoire.";
        else if (nomPropre.Length > LongueurMaxNom)
            erreurs[nameof(Client.Nom)] = $"Le nom du client ne peut pas dépasser {LongueurMaxNom} caractères.";

        var resultatTel = TelephoneHelper.Normaliser(source.Telephone);
        if (!resultatTel.Valide || string.IsNullOrEmpty(resultatTel.Valeur))
            erreurs[nameof(Client.Telephone)] = resultatTel.Message ?? "Numéro de téléphone invalide";

        var emailPropre = string.IsNullOrWhiteSpace(source.Email) ? null : source.Email.Trim();
        if (emailPropre is not null)
        {
            if (emailPropre.Length > LongueurMaxEmail)
                erreurs[nameof(Client.Email)] = $"L'e-mail ne peut pas dépasser {LongueurMaxEmail} caractères.";
            else if (!RegexEmail().IsMatch(emailPropre))
                erreurs[nameof(Client.Email)] = "Adresse e-mail invalide.";
        }

        var adressePropre = string.IsNullOrWhiteSpace(source.Adresse) ? null : source.Adresse.Trim();
        if (adressePropre is not null && adressePropre.Length > LongueurMaxAdresse)
            erreurs[nameof(Client.Adresse)] = $"L'adresse ne peut pas dépasser {LongueurMaxAdresse} caractères.";

        if (erreurs.Count > 0)
            return (null, erreurs);

        var nettoye = new Client
        {
            Id = source.Id,
            Nom = nomPropre,
            Telephone = resultatTel.Valeur!,
            Email = emailPropre,
            Adresse = adressePropre,
            PointsFidelite = source.PointsFidelite,
            CreeLe = source.CreeLe == default ? DateTime.Now : source.CreeLe
            , AccepteWhatsApp = source.AccepteWhatsApp
        };

        return (nettoye, erreurs);
    }

    private static ResultatClient ConstruireErreurDoublonTelephone(string nomProprietaire)
    {
        var message = $"Ce numéro appartient déjà à {nomProprietaire}";
        return new ResultatClient(
            false,
            message,
            null,
            new Dictionary<string, string> { [nameof(Client.Telephone)] = message });
    }

    private ResultatClient GererConflitDoublonConcurrent(string telephoneNormalise, Exception ex)
    {
        try
        {
            var proprietaire = _depot.ObtenirParTelephone(telephoneNormalise);
            if (proprietaire is not null)
                return ConstruireErreurDoublonTelephone(proprietaire.Nom);
        }
        catch (Exception exLecture)
        {
            Journal.Erreur("Erreur lors de la vérification du doublon concurrent", exLecture);
        }

        Journal.Erreur("Conflit d'unicité lors de l'enregistrement du client", ex);
        return new ResultatClient(
            false,
            "Ce numéro de téléphone est déjà utilisé.",
            null,
            new Dictionary<string, string> { [nameof(Client.Telephone)] = "Ce numéro de téléphone est déjà utilisé." });
    }

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]{2,}$")]
    private static partial Regex RegexEmail();
}
