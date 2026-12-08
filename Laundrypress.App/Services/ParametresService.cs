using System.Globalization;
using Laundrypress.App.Data;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;

namespace Laundrypress.App.Services;

/// <summary>
/// Service central des paramètres du pressing.
/// Charge les valeurs depuis la table parametre et les maintient en mémoire.
/// Une valeur manquante ou illisible est remplacée par la valeur par défaut
/// de CETTE clé uniquement, sans affecter les autres.
/// </summary>
public class ParametresService : IParametresService
{
    private readonly IParametreRepository _depot;
    private readonly AuthService _auth;

    public ParametresService(IParametreRepository depot, AuthService auth)
    {
        _depot = depot ?? throw new ArgumentNullException(nameof(depot));
        _auth = auth ?? throw new ArgumentNullException(nameof(auth));
    }

    public ParametresPressing Courants { get; private set; } = new();

    public event EventHandler? ParametresChanges;

    /// <summary>
    /// Recharge les paramètres depuis la base.
    /// Chaque clé absente ou illisible conserve sa valeur par défaut.
    /// Les nombres sont lus en InvariantCulture pour qu'un Windows
    /// configuré en français ne casse rien avec la virgule décimale.
    /// </summary>
    public async Task<ResultatOperation> RechargerAsync()
    {
        try
        {
            var donnees = await Task.Run(() => _depot.ObtenirTous());
            var defauts = new ParametresPressing();
            var resultat = new ParametresPressing();

            resultat.NomPressing = LireTexte(donnees, ClesParametres.NomPressing, defauts.NomPressing);
            resultat.Adresse = LireTexte(donnees, ClesParametres.Adresse, defauts.Adresse);
            resultat.Telephone = LireTexte(donnees, ClesParametres.Telephone, defauts.Telephone);
            resultat.Devise = LireTexte(donnees, ClesParametres.Devise, defauts.Devise);
            resultat.DelaiStandardJours = LireEntier(donnees, ClesParametres.DelaiStandardJours, defauts.DelaiStandardJours);
            resultat.DelaiUrgenceJours = LireEntier(donnees, ClesParametres.DelaiUrgenceJours, defauts.DelaiUrgenceJours);
            resultat.SupplementUrgencePourcent = LireEntier(donnees, ClesParametres.SupplementUrgencePourcent, defauts.SupplementUrgencePourcent);
            resultat.SeuilPointsRemise = LireEntier(donnees, ClesParametres.SeuilPointsRemise, defauts.SeuilPointsRemise);
            resultat.RemiseFidelitePourcent = LireEntier(donnees, ClesParametres.RemiseFidelitePourcent, defauts.RemiseFidelitePourcent);
            resultat.JoursAbandon = LireEntier(donnees, ClesParametres.JoursAbandon, defauts.JoursAbandon);
            resultat.Email = LireTexte(donnees, "FactureEmail", defauts.Email);
            resultat.Niu = LireTexte(donnees, "FactureNiu", defauts.Niu);
            resultat.Rccm = LireTexte(donnees, "FactureRccm", defauts.Rccm);
            resultat.MentionLegale = LireTexte(donnees, "FactureMentionLegale", defauts.MentionLegale);
            resultat.UrlFacture = LireTexte(donnees, "FactureUrl", defauts.UrlFacture);
            resultat.RappelApresJours = LireEntier(donnees, "RappelApresJours", defauts.RappelApresJours);
            resultat.RappelIntervalleJours = LireEntier(donnees, "RappelIntervalleJours", defauts.RappelIntervalleJours);
            resultat.RappelMax = LireEntier(donnees, "RappelMax", defauts.RappelMax);
            resultat.ModeleMessageRecu = LireTexte(donnees, "ModeleMessageRecu", defauts.ModeleMessageRecu);
            resultat.ModeleMessageRappel = LireTexte(donnees, "ModeleMessageRappel", defauts.ModeleMessageRappel);
            resultat.ModeleMessagePret = LireTexte(donnees, "ModeleMessagePret", defauts.ModeleMessagePret);

            Courants = resultat;
            return new ResultatOperation(true, "Paramètres chargés");
        }
        catch (Exception ex)
        {
            // Base injoignable : on conserve les valeurs actuelles en mémoire
            Journal.Erreur("Impossible de charger les paramètres depuis la base", ex);
            return new ResultatOperation(false, "Impossible de charger les paramètres. Les valeurs par défaut sont utilisées.");
        }
    }

    /// <summary>
    /// Valide et enregistre les paramètres en base en une seule transaction.
    /// Refuse si la validation échoue ou si l'utilisateur n'a pas les droits.
    /// </summary>
    public async Task<ResultatOperation> EnregistrerAsync(ParametresPressing nouveaux)
    {
        ArgumentNullException.ThrowIfNull(nouveaux);

        // Contrôle des droits : seul un admin peut modifier les paramètres
        if (!_auth.PeutAcceder(Ecrans.Parametres))
            return new ResultatOperation(false, "Accès refusé");

        var erreurs = nouveaux.Valider();
        if (erreurs.Count > 0)
            return new ResultatOperation(false, "Données invalides");

        try
        {
            var propres = new ParametresPressing
            {
                NomPressing = nouveaux.NomPressing.Trim(),
                Adresse = nouveaux.Adresse.Trim(),
                Telephone = nouveaux.Telephone.Trim(),
                Devise = nouveaux.Devise.Trim(),
                DelaiStandardJours = nouveaux.DelaiStandardJours,
                DelaiUrgenceJours = nouveaux.DelaiUrgenceJours,
                SupplementUrgencePourcent = nouveaux.SupplementUrgencePourcent,
                SeuilPointsRemise = nouveaux.SeuilPointsRemise,
                RemiseFidelitePourcent = nouveaux.RemiseFidelitePourcent,
                JoursAbandon = nouveaux.JoursAbandon,
                Email = nouveaux.Email.Trim(), Niu = nouveaux.Niu.Trim(), Rccm = nouveaux.Rccm.Trim(),
                MentionLegale = nouveaux.MentionLegale.Trim(), UrlFacture = nouveaux.UrlFacture.Trim(),
                RappelApresJours = nouveaux.RappelApresJours, RappelIntervalleJours = nouveaux.RappelIntervalleJours,
                RappelMax = nouveaux.RappelMax, ModeleMessageRecu = nouveaux.ModeleMessageRecu.Trim(), ModeleMessageRappel = nouveaux.ModeleMessageRappel.Trim(), ModeleMessagePret = nouveaux.ModeleMessagePret.Trim()
            };

            var paires = new Dictionary<string, string>
            {
                [ClesParametres.NomPressing] = propres.NomPressing,
                [ClesParametres.Adresse] = propres.Adresse,
                [ClesParametres.Telephone] = propres.Telephone,
                [ClesParametres.Devise] = propres.Devise,
                [ClesParametres.DelaiStandardJours] = propres.DelaiStandardJours.ToString(CultureInfo.InvariantCulture),
                [ClesParametres.DelaiUrgenceJours] = propres.DelaiUrgenceJours.ToString(CultureInfo.InvariantCulture),
                [ClesParametres.SupplementUrgencePourcent] = propres.SupplementUrgencePourcent.ToString(CultureInfo.InvariantCulture),
                [ClesParametres.SeuilPointsRemise] = propres.SeuilPointsRemise.ToString(CultureInfo.InvariantCulture),
                [ClesParametres.RemiseFidelitePourcent] = propres.RemiseFidelitePourcent.ToString(CultureInfo.InvariantCulture),
                [ClesParametres.JoursAbandon] = propres.JoursAbandon.ToString(CultureInfo.InvariantCulture),
                ["FactureEmail"] = propres.Email, ["FactureNiu"] = propres.Niu, ["FactureRccm"] = propres.Rccm,
                ["FactureMentionLegale"] = propres.MentionLegale, ["FactureUrl"] = propres.UrlFacture,
                ["RappelApresJours"] = propres.RappelApresJours.ToString(CultureInfo.InvariantCulture),
                ["RappelIntervalleJours"] = propres.RappelIntervalleJours.ToString(CultureInfo.InvariantCulture),
                ["RappelMax"] = propres.RappelMax.ToString(CultureInfo.InvariantCulture),
                ["ModeleMessageRecu"] = propres.ModeleMessageRecu, ["ModeleMessageRappel"] = propres.ModeleMessageRappel,
                ["ModeleMessagePret"] = propres.ModeleMessagePret
            };

            await Task.Run(() => _depot.DefinirPlusieurs(paires));

            Courants = propres;
            ParametresChanges?.Invoke(this, EventArgs.Empty);
            return new ResultatOperation(true, "Paramètres enregistrés");
        }
        catch (Exception ex)
        {
            Journal.Erreur("Impossible d'enregistrer les paramètres en base", ex);
            return new ResultatOperation(false, "Une erreur est survenue lors de l’accès aux données. Consultez le journal pour le détail.");
        }
    }

    // --- Lecture sécurisée depuis le dictionnaire ---

    private static string LireTexte(Dictionary<string, string> donnees, string cle, string parDefaut)
    {
        if (donnees.TryGetValue(cle, out var valeur) && !string.IsNullOrWhiteSpace(valeur))
            return valeur;
        return parDefaut;
    }

    private static int LireEntier(Dictionary<string, string> donnees, string cle, int parDefaut)
    {
        if (!donnees.TryGetValue(cle, out var texte))
            return parDefaut;

        // InvariantCulture pour éviter les problèmes de virgule/point décimal
        if (int.TryParse(texte, NumberStyles.Integer, CultureInfo.InvariantCulture, out var valeur))
            return valeur;

        Journal.Erreur($"Valeur illisible pour le paramètre '{cle}' : attendu un entier, reçu '{texte}'. Valeur par défaut utilisée.");
        return parDefaut;
    }
}
