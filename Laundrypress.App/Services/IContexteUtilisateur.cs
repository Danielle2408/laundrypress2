using Laundrypress.App.Models;

namespace Laundrypress.App.Services;

/// <summary>
/// Abstrait la session et les droits de l'employé actuellement connecté,
/// afin que CommandeService reste testable sans état statique global.
/// </summary>
public interface IContexteUtilisateur
{
    Utilisateur? UtilisateurCourant { get; }

    /// <summary>
    /// Indique si l'utilisateur courant peut annuler une commande déjà payée.
    /// Par défaut réservé à l'administrateur.
    /// </summary>
    bool PeutAnnulerCommandePayee => UtilisateurCourant?.Role == RoleUtilisateur.Admin;
}

/// <summary>
/// Implémentation de production lisant directement la session active et AuthService.
/// </summary>
public sealed class ContexteSessionUtilisateur : IContexteUtilisateur
{
    private readonly AuthService _auth;

    public ContexteSessionUtilisateur(AuthService auth)
    {
        _auth = auth ?? throw new ArgumentNullException(nameof(auth));
    }

    public Utilisateur? UtilisateurCourant => Session.UtilisateurCourant;

    public bool PeutAnnulerCommandePayee => _auth.PeutAnnulerCommandePayee();
}
