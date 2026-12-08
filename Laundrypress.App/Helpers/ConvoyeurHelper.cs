using Laundrypress.App.Models;

namespace Laundrypress.App.Helpers;

/// <summary>Règles d'affichage communes au convoyeur des commandes.</summary>
public static class ConvoyeurHelper
{
    private static readonly IReadOnlyList<string> _etapes = ["Reçu", "En traitement", "Prêt", "Retiré"];

    public static IReadOnlyList<string> Etapes => _etapes;

    public static int PositionEtape(StatutCommande statut) => statut switch
    {
        StatutCommande.Recu => 0,
        StatutCommande.EnTraitement => 1,
        StatutCommande.Pret => 2,
        StatutCommande.Retire => 3,
        StatutCommande.Annule => -1,
        _ => -1
    };
}
