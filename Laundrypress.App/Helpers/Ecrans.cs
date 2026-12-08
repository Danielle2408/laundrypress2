namespace Laundrypress.App.Helpers;

/// <summary>
/// Décrit un écran navigable du menu principal.
/// </summary>
public record DefinitionEcran(string Nom, string Libelle, string CleIcone);

/// <summary>
/// Constantes et liste ordonnée des écrans de l'application.
/// Évite les chaînes magiques dispersées dans le code de navigation.
/// </summary>
public static class Ecrans
{
    public const string Dashboard = "Dashboard";
    public const string Depot = "Depot";
    public const string Commandes = "Commandes";
    public const string Retrait = "Retrait";
    public const string Caisse = "Caisse";
    public const string Incidents = "Incidents";
    public const string Clients = "Clients";
    public const string Tarifs = "Tarifs";
    public const string Statistiques = "Statistiques";
    public const string Utilisateurs = "Utilisateurs";
    public const string Parametres = "Parametres";
    public const string Rappels = "Rappels";

    /// <summary>
    /// Liste ordonnée des écrans affichés dans le menu latéral.
    /// </summary>
    public static IReadOnlyList<DefinitionEcran> Tous { get; } =
    [
        new DefinitionEcran(Dashboard,    "Tableau de bord", "IconeTableauDeBord"),
        new DefinitionEcran(Depot,        "Nouveau dépôt",   "IconeDepot"),
        new DefinitionEcran(Commandes,    "Commandes",       "IconeCommandes"),
        new DefinitionEcran(Retrait,      "Retrait",         "IconeRetrait"),
        new DefinitionEcran(Caisse,       "Caisse",          "IconeCaisse"),
        new DefinitionEcran(Incidents,    "Incidents",       "IconeIncidents"),
        new DefinitionEcran(Clients,      "Clients",         "IconeClients"),
        new DefinitionEcran(Tarifs,       "Tarifs",          "IconeTarifs"),
        new DefinitionEcran(Statistiques, "Statistiques",    "IconeStatistiques"),
        new DefinitionEcran(Utilisateurs, "Utilisateurs",    "IconeUtilisateurs"),
        new DefinitionEcran(Parametres,   "Paramètres",      "IconeParametres"),
        new DefinitionEcran(Rappels,      "Rappels",         "IconeRappels")
    ];

    /// <summary>
    /// Vérifie si un nom d'écran correspond à l'un des écrans déclarés.
    /// </summary>
    public static bool EstConnu(string nom)
    {
        if (string.IsNullOrWhiteSpace(nom))
            return false;

        foreach (var ecran in Tous)
        {
            if (string.Equals(ecran.Nom, nom, StringComparison.Ordinal))
                return true;
        }

        return false;
    }
}
