using System.Data.Common;
using Laundrypress.App.Data;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;

namespace Laundrypress.App.Services;

/// <summary>
/// Gestion du programme de fidélité (section 4.6 du cahier des charges) :
/// calcul des points gagnés au retrait, vérification d'éligibilité et consommation atomique.
/// Lit SeuilPointsRemise et RemiseFidelitePourcent directement depuis IParametresService
/// à chaque appel pour répercuter sans redémarrage les modifications faites dans Paramètres.
/// </summary>
public class FideliteService : IFideliteService
{
    private const decimal TrancheParPointFcfa = 1000m;
    private const string MessageBaseInjoignable = "Base de données injoignable. Vérifiez la connexion au serveur.";

    private readonly IClientRepository _depot;
    private readonly IParametresService _parametres;

    public FideliteService(IClientRepository depot, IParametresService parametres)
    {
        _depot = depot ?? throw new ArgumentNullException(nameof(depot));
        _parametres = parametres ?? throw new ArgumentNullException(nameof(parametres));
    }

    /// <summary>
    /// Calcule le nombre de points gagnés : 1 point par tranche complète de 1 000 FCFA
    /// (division entière vers le bas ; 0 si le total est négatif).
    /// </summary>
    public int CalculerPoints(decimal totalCommande)
    {
        if (totalCommande <= 0m)
            return 0;

        return (int)Math.Floor(totalCommande / TrancheParPointFcfa);
    }

    /// <summary>
    /// Indique si le solde du client permet d'appliquer la remise fidélité.
    /// </summary>
    public bool PeutUtiliserRemise(int pointsClient)
    {
        var seuil = _parametres.Courants.SeuilPointsRemise;
        return seuil > 0 && pointsClient >= seuil;
    }

    /// <summary>
    /// Renvoie le pourcentage de remise applicable (0 si le seuil n'est pas atteint).
    /// </summary>
    public decimal ObtenirRemisePourcent(int pointsClient)
    {
        return PeutUtiliserRemise(pointsClient)
            ? _parametres.Courants.RemiseFidelitePourcent
            : 0m;
    }

    /// <summary>
    /// Nombre de points encore nécessaires pour débloquer la remise (0 si déjà atteint).
    /// </summary>
    public int PointsAvantRemise(int pointsClient)
    {
        var seuil = Math.Max(0, _parametres.Courants.SeuilPointsRemise);
        var solde = Math.Max(0, pointsClient);
        return Math.Max(0, seuil - solde);
    }

    /// <summary>
    /// Débite atomiquement SeuilPointsRemise points sur le compte du client.
    /// Accepte la transaction en cours (Dépôt) pour garantir l'atomicité commande + points.
    /// Si le solde devient insuffisant entre-temps (ex. deux caisses simultanées), rien n'est retiré.
    /// </summary>
    public ResultatOperation UtiliserPoints(int clientId, DbTransaction? transaction = null)
    {
        var seuil = _parametres.Courants.SeuilPointsRemise;
        if (seuil <= 0)
            return new ResultatOperation(false, "Le seuil de points de fidélité est invalide.");

        try
        {
            var nouveauSolde = _depot.RetirerPoints(clientId, seuil, transaction);
            if (nouveauSolde is null)
                return new ResultatOperation(false, $"Solde de points insuffisant ({seuil} points requis).");

            return new ResultatOperation(true, $"{seuil} points utilisés");
        }
        catch (Exception ex)
        {
            Journal.Erreur($"Impossible d'utiliser les points de fidélité du client #{clientId}", ex);
            return new ResultatOperation(false, MessageBaseInjoignable);
        }
    }

    /// <summary>
    /// Crédite les points calculés lors du retrait effectif d'une commande (avec transaction optionnelle).
    /// Retourne les points crédités et le nouveau solde pour afficher le reçu de retrait.
    /// </summary>
    public ResultatPointsRetrait AjouterPointsPourRetrait(
        int clientId,
        decimal totalCommande,
        DbTransaction? transaction = null)
    {
        var points = CalculerPoints(totalCommande);
        try
        {
            var nouveauSolde = _depot.AjouterPoints(clientId, points, transaction);
            var message = points == 0 ? "Aucun point gagné pour ce montant" : $"{points} point(s) de fidélité crédité(s)";
            return new ResultatPointsRetrait(true, message, points, nouveauSolde);
        }
        catch (Exception ex)
        {
            Journal.Erreur($"Impossible de créditer les points du client #{clientId}", ex);
            return new ResultatPointsRetrait(false, MessageBaseInjoignable, 0, 0);
        }
    }
}
