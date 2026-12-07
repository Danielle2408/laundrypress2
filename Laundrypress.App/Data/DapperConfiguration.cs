using Dapper;

namespace Laundrypress.App.Data;

/// <summary>
/// Configuration globale de Dapper.
/// </summary>
public static class DapperConfiguration
{
    /// <summary>
    /// Active la correspondance automatique entre les colonnes snake_case
    /// de PostgreSQL et les propriétés PascalCase des modèles C#.
    /// Exemple : mot_de_passe_hash => MotDePasseHash.
    /// </summary>
    public static void Initialiser()
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }
}
