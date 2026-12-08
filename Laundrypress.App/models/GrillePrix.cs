using Laundrypress.App.Helpers;

namespace Laundrypress.App.Models;

/// <summary>
/// Représente l'état éditable d'une grille des prix (lignes = types de vêtements,
/// colonnes = services). Logique pure sans dépendance WPF, entièrement testable.
/// </summary>
public class GrillePrix
{
    private const string MessageMontantInvalide = "Saisissez un montant entier positif";

    private readonly Dictionary<(int TypeVetementId, int ServiceId), decimal> _origine = [];
    private readonly Dictionary<(int TypeVetementId, int ServiceId), decimal> _valeursCourantes = [];
    private readonly Dictionary<(int TypeVetementId, int ServiceId), string> _erreurs = [];

    /// <summary>
    /// Indique si au moins une cellule contient une saisie invalide.
    /// </summary>
    public bool AUneErreur => _erreurs.Count > 0;

    /// <summary>
    /// Nombre de cellules dont la valeur diffère de l'état d'origine.
    /// </summary>
    public int NombreModifications => ObtenirModifications().Count;

    /// <summary>
    /// Charge les données d'origine de la grille et réinitialise les modifications/erreurs.
    /// </summary>
    public void Charger(
        IEnumerable<TypeVetement> types,
        IEnumerable<Service> services,
        IEnumerable<Tarif> tarifs)
    {
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(tarifs);

        _origine.Clear();
        _valeursCourantes.Clear();
        _erreurs.Clear();

        foreach (var tarif in tarifs)
        {
            var cle = (tarif.TypeVetementId, tarif.ServiceId);
            _origine[cle] = tarif.Prix;
            _valeursCourantes[cle] = tarif.Prix;
        }
    }

    /// <summary>
    /// Analyse le texte saisi pour une cellule.
    /// Si invalide, mémorise l'erreur pour cette cellule sans retenir la valeur.
    /// Si valide, efface l'erreur et met à jour (ou supprime si null) la valeur courante.
    /// </summary>
    public void DefinirTexte(int typeId, int serviceId, string? texte)
    {
        var cle = (typeId, serviceId);
        var analyse = MonnaieHelper.AnalyserMontant(texte);

        if (!analyse.Valide)
        {
            _erreurs[cle] = MessageMontantInvalide;
            return;
        }

        _erreurs.Remove(cle);

        if (analyse.Valeur.HasValue)
            _valeursCourantes[cle] = analyse.Valeur.Value;
        else
            _valeursCourantes.Remove(cle);
    }

    /// <summary>
    /// Renvoie la valeur actuelle retenue pour une cellule, ou null si la cellule est vide.
    /// </summary>
    public decimal? ObtenirValeur(int typeId, int serviceId)
    {
        return _valeursCourantes.TryGetValue((typeId, serviceId), out var valeur) ? valeur : null;
    }

    /// <summary>
    /// Indique si la cellule diffère de sa valeur d'origine.
    /// </summary>
    public bool EstModifiee(int typeId, int serviceId)
    {
        var cle = (typeId, serviceId);
        var aOrigine = _origine.TryGetValue(cle, out var orig);
        var aCourante = _valeursCourantes.TryGetValue(cle, out var cour);

        if (!aOrigine && !aCourante)
            return false;

        return aOrigine != aCourante || orig != cour;
    }

    /// <summary>
    /// Indique si la cellule est actuellement en état d'erreur.
    /// </summary>
    public bool EstEnErreur(int typeId, int serviceId) =>
        _erreurs.ContainsKey((typeId, serviceId));

    /// <summary>
    /// Renvoie le message d'erreur associé à une cellule, ou null.
    /// </summary>
    public string? ObtenirErreurCellule(int typeId, int serviceId) =>
        _erreurs.GetValueOrDefault((typeId, serviceId));

    /// <summary>
    /// Renvoie toutes les erreurs de cellules en cours.
    /// </summary>
    public IReadOnlyDictionary<(int TypeVetementId, int ServiceId), string> ObtenirErreurs() =>
        new Dictionary<(int TypeVetementId, int ServiceId), string>(_erreurs);

    /// <summary>
    /// Liste des seules cellules dont la valeur actuelle diffère de l'origine.
    /// Une cellule remise à sa valeur d'origine n'y figure pas ;
    /// une cellule vidée alors qu'elle avait un prix donne Prix = null.
    /// </summary>
    public IReadOnlyList<ModificationPrix> ObtenirModifications()
    {
        var cles = new HashSet<(int TypeVetementId, int ServiceId)>(_origine.Keys);
        cles.UnionWith(_valeursCourantes.Keys);

        var modifications = new List<ModificationPrix>();
        foreach (var cle in cles.OrderBy(c => c.TypeVetementId).ThenBy(c => c.ServiceId))
        {
            if (EstModifiee(cle.TypeVetementId, cle.ServiceId))
                modifications.Add(new ModificationPrix(cle.ServiceId, cle.TypeVetementId, ObtenirValeur(cle.TypeVetementId, cle.ServiceId)));
        }

        return modifications;
    }

    /// <summary>
    /// Annule toutes les modifications et erreurs en revenant aux valeurs d'origine.
    /// </summary>
    public void Annuler()
    {
        _erreurs.Clear();
        _valeursCourantes.Clear();
        foreach (var (cle, prix) in _origine)
            _valeursCourantes[cle] = prix;
    }

    /// <summary>
    /// Considère les valeurs actuelles comme les nouvelles valeurs d'origine
    /// après un enregistrement réussi en base.
    /// </summary>
    public void ValiderEnregistrement()
    {
        _erreurs.Clear();
        _origine.Clear();
        foreach (var (cle, prix) in _valeursCourantes)
            _origine[cle] = prix;
    }
}
