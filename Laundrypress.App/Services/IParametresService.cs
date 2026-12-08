using Laundrypress.App.Models;

namespace Laundrypress.App.Services;

/// <summary>
/// Contrat du service de paramètres du pressing.
/// Permet aux futurs modules (CommandeService, FideliteService, IncidentService)
/// de recevoir ce service par leur constructeur sans dépendance concrète.
/// </summary>
public interface IParametresService
{
    /// <summary>
    /// Paramètres actuellement en mémoire, jamais null.
    /// Initialisé avec les valeurs par défaut jusqu'au premier RechargerAsync.
    /// </summary>
    ParametresPressing Courants { get; }

    /// <summary>
    /// Recharge les paramètres depuis la base de données.
    /// En cas d'erreur, conserve les valeurs en mémoire et renvoie un échec.
    /// </summary>
    Task<ResultatOperation> RechargerAsync();

    /// <summary>
    /// Valide et enregistre les paramètres en base, met à jour Courants
    /// et déclenche ParametresChanges en cas de succès.
    /// </summary>
    Task<ResultatOperation> EnregistrerAsync(ParametresPressing nouveaux);

    /// <summary>
    /// Déclenché après chaque enregistrement réussi.
    /// MainViewModel s'y abonne pour mettre à jour le logo et le titre.
    /// </summary>
    event EventHandler? ParametresChanges;
}
