using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Laundrypress.App.ViewModels;

/// <summary>
/// Classe de base pour tous les ViewModels, implémente INotifyPropertyChanged
/// pour la liaison de données WPF.
/// </summary>
public abstract class ViewModelBase : INotifyPropertyChanged // ABSTRACTION : fournit le comportement commun aux modèles de présentation.
{
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Notifie l'interface qu'une propriété a changé.
    /// </summary>
    protected void OnPropertyChanged([CallerMemberName] string? nomPropriete = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nomPropriete));
    }

    /// <summary>
    /// Affecte la nouvelle valeur au champ et déclenche la notification
    /// uniquement si la valeur a réellement changé.
    /// </summary>
    /// <returns>true si la valeur a changé, false sinon.</returns>
    protected bool SetProperty<T>(ref T champ, T valeur, [CallerMemberName] string? nom = null)
    {
        if (EqualityComparer<T>.Default.Equals(champ, valeur))
            return false;

        champ = valeur;
        OnPropertyChanged(nom);
        return true;
    }
}
