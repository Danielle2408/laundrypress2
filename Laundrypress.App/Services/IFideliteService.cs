using System.Data.Common;
using Laundrypress.App.Models;

namespace Laundrypress.App.Services;

/// <summary>Contrat de fidélité partagé par le dépôt, le retrait et leurs tests.</summary>
public interface IFideliteService
{
    int CalculerPoints(decimal totalCommande);
    bool PeutUtiliserRemise(int pointsClient);
    decimal ObtenirRemisePourcent(int pointsClient);
    int PointsAvantRemise(int pointsClient);
    ResultatOperation UtiliserPoints(int clientId, DbTransaction? transaction = null);
    ResultatPointsRetrait AjouterPointsPourRetrait(int clientId, decimal totalCommande, DbTransaction? transaction = null);
}
