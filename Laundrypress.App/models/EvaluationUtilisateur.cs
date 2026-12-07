namespace Laundrypress.App.Models;

/// <summary>Actions administratives permises pour un compte donné et leurs motifs de refus.</summary>
public sealed record EvaluationUtilisateur(
    bool PeutDesactiver,
    bool PeutReactiver,
    bool PeutChangerRole,
    bool PeutReinitialiserMotDePasse,
    string? RaisonDesactiver,
    string? RaisonReactiver,
    string? RaisonChangerRole,
    string? RaisonReinitialiserMotDePasse);
