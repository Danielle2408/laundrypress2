using Laundrypress.App.Models;

namespace Laundrypress.App.Helpers;

public sealed record EvaluationRappel(bool Eligible, string Raison);

/// <summary>Centralise les conditions de relance pour les écrans et l'envoi.</summary>
public static class RegleRappel
{
    public static EvaluationRappel Evaluer(StatutCommande statutCommande, DateTime datePret, DateTime maintenant,
        int nombreRappelsDejaEnvoyes, DateTime? dateDernierRappel, ParametresPressing parametres,
        bool consentement, bool telephoneValide)
    {
        if (statutCommande != StatutCommande.Pret) return new(false, "La commande n'est pas prête.");
        var jours = Math.Max(0, (maintenant.Date - datePret.Date).Days);
        if (jours < parametres.RappelApresJours) return new(false, $"Prête depuis {jours} jour{(jours > 1 ? "s" : "")} seulement.");
        if (nombreRappelsDejaEnvoyes >= parametres.RappelMax) return new(false, $"{parametres.RappelMax} rappels déjà envoyés.");
        if (dateDernierRappel is { } dernier)
        {
            var depuis = Math.Max(0, (maintenant.Date - dernier.Date).Days);
            if (depuis < parametres.RappelIntervalleJours) return new(false, $"Dernier rappel il y a {depuis} jour{(depuis > 1 ? "s" : "")}.");
        }
        if (!consentement) return new(false, "Pas de consentement WhatsApp.");
        if (!telephoneValide) return new(false, "Téléphone invalide.");
        return new(true, "À rappeler.");
    }
}
