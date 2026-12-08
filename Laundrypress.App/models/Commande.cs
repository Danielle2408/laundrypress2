using Laundrypress.App.Helpers;

namespace Laundrypress.App.Models;

/// <summary>
/// Commande de pressing déposée par un client.
/// Les montants sont en FCFA (decimal sans décimales à l'affichage).
/// </summary>
public class Commande
{
    public int Id { get; set; }
    public string NumeroTicket { get; set; } = string.Empty;
    public int ClientId { get; set; }
    public int UtilisateurId { get; set; }
    public DateTime DateDepot { get; set; }
    public DateTime DatePrevue { get; set; }
    public DateTime? DateRetrait { get; set; }
    public StatutCommande Statut { get; set; }
    public bool Urgent { get; set; }
    public decimal RemisePourcent { get; set; }
    public decimal MontantTotal { get; set; }
    public decimal MontantPaye { get; set; }
    public string? Remarque { get; set; }

    /// <summary>
    /// Montant restant à régler par le client.
    /// Propriété calculée en lecture seule pour que Dapper l'ignore.
    /// </summary>
    public decimal ResteAPayer => MontantTotal - MontantPaye;

    /// <summary>
    /// Détermine si la commande est en retard à un instant donné.
    /// Une commande est en retard si sa date prévue est dépassée
    /// et qu'elle n'a pas encore été retirée ni annulée.
    /// </summary>
    public bool EstEnRetardLe(DateTime instant) =>
        RegleRetard.EstEnRetard(Statut, DatePrevue, instant);

    /// <summary>
    /// Indique si la commande est actuellement en retard.
    /// </summary>
    public bool EstEnRetard => EstEnRetardLe(DateTime.Now);
}
