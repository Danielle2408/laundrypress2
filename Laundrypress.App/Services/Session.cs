using Laundrypress.App.Models;

namespace Laundrypress.App.Services;

/// <summary>
/// Représente la session utilisateur courante dans l'application.
/// Centralise l'utilisateur connecté et notifie l'interface à chaque changement d'état.
/// </summary>
public static class Session
{
    /// <summary>
    /// Utilisateur actuellement connecté, ou null si aucune session n'est ouverte.
    /// </summary>
    public static Utilisateur? UtilisateurCourant { get; private set; } // ENCAPSULATION : seule Session peut modifier le compte courant.

    /// <summary>
    /// Indique si un utilisateur est actuellement authentifié.
    /// </summary>
    public static bool EstConnecte => UtilisateurCourant is not null;

    /// <summary>
    /// Indique si l'utilisateur courant possède les droits d'administrateur.
    /// </summary>
    public static bool EstAdmin => UtilisateurCourant?.Role == RoleUtilisateur.Admin;

    /// <summary>
    /// Déclenché lorsqu'une session est ouverte ou fermée.
    /// </summary>
    public static event EventHandler? Changee;

    /// <summary>
    /// Ouvre une session pour l'utilisateur authentifié.
    /// </summary>
    public static void Ouvrir(Utilisateur utilisateur)
    {
        ArgumentNullException.ThrowIfNull(utilisateur);
        UtilisateurCourant = utilisateur;
        Changee?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>
    /// Ferme la session en cours et réinitialise l'état d'authentification.
    /// </summary>
    public static void Fermer()
    {
        UtilisateurCourant = null;
        Changee?.Invoke(null, EventArgs.Empty);
    }
}
