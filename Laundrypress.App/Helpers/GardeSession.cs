using Laundrypress.App.Models;

namespace Laundrypress.App.Helpers;

/// <summary>Décide de maintenir, rafraîchir ou terminer une session selon l'état serveur.</summary>
public static class GardeSession
{
    public static DecisionGarde Evaluer(Utilisateur utilisateurSession, Utilisateur? utilisateurEnBase, bool lectureReussie)
    {
        ArgumentNullException.ThrowIfNull(utilisateurSession);
        if (!lectureReussie) return new(TypeDecisionGarde.Aucune);
        if (utilisateurEnBase is null || !utilisateurEnBase.Actif)
            return new(TypeDecisionGarde.Deconnecter, "Votre compte a été désactivé");
        if (utilisateurSession.Role != utilisateurEnBase.Role || !string.Equals(utilisateurSession.Nom, utilisateurEnBase.Nom, StringComparison.Ordinal))
            return new(TypeDecisionGarde.MettreAJour, "Vos droits ont été modifiés");
        return new(TypeDecisionGarde.Aucune);
    }
}
