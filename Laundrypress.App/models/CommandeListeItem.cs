using Laundrypress.App.Helpers;

namespace Laundrypress.App.Models;

/// <summary>
/// Représentation allégée d'une commande destinée aux listes, recherches et tableaux.
/// Agrège les coordonnées essentielles du client via jointure SQL.
/// </summary>
public class CommandeListeItem
{
    public int Id { get; set; }
    public string NumeroTicket { get; set; } = string.Empty;
    public int ClientId { get; set; }
    public string ClientNom { get; set; } = string.Empty;
    public string ClientTelephone { get; set; } = string.Empty;
    public DateTime DateDepot { get; set; }
    public DateTime DatePrevue { get; set; }
    public DateTime? DateRetrait { get; set; }
    public StatutCommande Statut { get; set; }
    public bool Urgent { get; set; }
    public decimal RemisePourcent { get; set; }
    public decimal MontantTotal { get; set; }
    public decimal MontantPaye { get; set; }

    /// <summary>
    /// Montant restant à régler par le client.
    /// Propriété calculée en lecture seule ignorée par Dapper.
    /// </summary>
    public decimal ResteAPayer => MontantTotal - MontantPaye;

    /// <summary>
    /// Détermine si la commande est en retard à un instant donné.
    /// Délègue à la règle métier centralisée dans RegleRetard.
    /// </summary>
    public bool EstEnRetardLe(DateTime instant) =>
        RegleRetard.EstEnRetard(Statut, DatePrevue, instant);

    /// <summary>
    /// Indique si la commande est actuellement en retard.
    /// </summary>
    public bool EstEnRetard => EstEnRetardLe(DateTime.Now);
}
