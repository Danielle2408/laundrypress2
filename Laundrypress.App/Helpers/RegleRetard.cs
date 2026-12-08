using Laundrypress.App.Models;

namespace Laundrypress.App.Helpers;

/// <summary>
/// Règle métier unique déterminant si une commande est en retard (section 4.3).
/// Centralisée ici pour garantir la même logique entre Commande, CommandeListeItem
/// et les futurs écrans sans duplication de condition.
/// </summary>
public static class RegleRetard
{
    /// <summary>
    /// Vrai lorsque la date prévue est strictement dépassée par l'instant donné
    /// et que la commande n'est ni retirée ni annulée.
    /// </summary>
    public static bool EstEnRetard(StatutCommande statut, DateTime datePrevue, DateTime instant)
    {
        return datePrevue < instant
            && statut is StatutCommande.Recu
                      or StatutCommande.EnTraitement
                      or StatutCommande.Pret;
    }
}
