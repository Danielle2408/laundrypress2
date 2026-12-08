using Laundrypress.App.Models;

namespace Laundrypress.App.Helpers;

public enum CodeRefus { Aucun, AccesRefuse, DejaRetire, Annulee, PasPret, ResteAPayer }
public record EvaluationRetrait(bool Autorise, CodeRefus Code, string? Message);

public static class RegleRetrait
{
    public static EvaluationRetrait Evaluer(StatutCommande statut, decimal resteAPayer,
        DateTime? dateRetrait, RoleUtilisateur? role, string devise)
    {
        if (role is null or RoleUtilisateur.Operateur) return new(false, CodeRefus.AccesRefuse, "Accès refusé");
        if (statut == StatutCommande.Retire) return new(false, CodeRefus.DejaRetire,
            $"Déjà retiré{(dateRetrait.HasValue ? " le " + FormatDate.Complet(dateRetrait.Value) : string.Empty)}");
        if (statut == StatutCommande.Annule) return new(false, CodeRefus.Annulee, "Commande annulée");
        if (statut is StatutCommande.Recu or StatutCommande.EnTraitement)
            return new(false, CodeRefus.PasPret, "Linge pas encore prêt");
        if (resteAPayer > 0) return new(false, CodeRefus.ResteAPayer, $"Il reste {MonnaieHelper.Formater(resteAPayer, devise)} à payer");
        return new(true, CodeRefus.Aucun, null);
    }
}
