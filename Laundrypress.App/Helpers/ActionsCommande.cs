using Laundrypress.App.Models;
using Laundrypress.App.Services;

namespace Laundrypress.App.Helpers;

public sealed record ActionsDisponibles(
    bool PeutAvancer,
    StatutCommande? StatutSuivant,
    string? LibelleAvancer,
    bool PeutAllerAuRetrait,
    string LibelleRetrait,
    bool PeutRelaver,
    string LibelleRelavage,
    bool PeutAnnuler,
    string? RaisonAnnulationImpossible);

/// <summary>Déduit les actions visibles à partir du workflow partagé du service.</summary>
public static class ActionsCommande
{
    public static ActionsDisponibles Pour(StatutCommande statut, RoleUtilisateur role, decimal montantPaye)
    {
        var suivant = statut switch
        {
            StatutCommande.Recu => StatutCommande.EnTraitement,
            StatutCommande.EnTraitement => StatutCommande.Pret,
            _ => (StatutCommande?)null
        };
        var peutAvancer = suivant.HasValue && CommandeService.TransitionAutorisee(statut, suivant.Value, role);
        var peutRetirer = statut == StatutCommande.Pret && CommandeService.TransitionAutorisee(statut, StatutCommande.Retire, role);
        var peutRelaver = statut == StatutCommande.Pret && CommandeService.TransitionAutorisee(statut, StatutCommande.EnTraitement, role);

        string? raison = null;
        var peutAnnuler = CommandeService.TransitionAutorisee(statut, StatutCommande.Annule, role);
        if (statut is StatutCommande.Retire or StatutCommande.Annule)
        {
            peutAnnuler = false;
            raison = "Commande terminée";
        }
        else if (role == RoleUtilisateur.Operateur)
        {
            peutAnnuler = false;
            raison = "Seuls un administrateur ou un caissier peuvent annuler cette commande";
        }
        else if (peutAnnuler && montantPaye > 0m && role != RoleUtilisateur.Admin)
        {
            peutAnnuler = false;
            raison = "Commande déjà payée : seul un administrateur peut l'annuler";
        }

        return new ActionsDisponibles(
            peutAvancer,
            peutAvancer ? suivant : null,
            peutAvancer ? suivant switch
            {
                StatutCommande.EnTraitement => "Passer à En traitement",
                StatutCommande.Pret => "Passer à Prêt",
                _ => null
            } : null,
            peutRetirer,
            "Aller au retrait",
            peutRelaver,
            "Renvoyer en traitement",
            peutAnnuler,
            raison);
    }
}
