namespace Laundrypress.App.Data;

/// <summary>
/// Contrat d'accès à la table parametre (clé / valeur).
/// Interface injectable pour faciliter les tests unitaires avec un faux dépôt.
/// </summary>
public interface IParametreRepository
{
    /// <summary>
    /// Renvoie toutes les paires clé-valeur stockées en base.
    /// </summary>
    Dictionary<string, string> ObtenirTous();

    /// <summary>
    /// Renvoie la valeur associée à la clé, ou null si absente.
    /// </summary>
    string? Obtenir(string cle);

    /// <summary>
    /// Insère ou met à jour une paire clé-valeur (upsert).
    /// </summary>
    void Definir(string cle, string valeur);

    /// <summary>
    /// Insère ou met à jour plusieurs paires dans une seule transaction.
    /// </summary>
    void DefinirPlusieurs(IDictionary<string, string> paires);
}
