using System.Windows;

namespace Laundrypress.App.Helpers;

/// <summary>
/// Propriétés attachées pour les éléments du menu latéral et les champs de saisie.
/// Évite les liaisons fragiles sur Tag ou DataContext dans les ControlTemplates.
/// </summary>
public static class ProprietesStyle
{
    /// <summary>
    /// Indique si un bouton de menu latéral représente l'écran actif.
    /// </summary>
    public static readonly DependencyProperty EstActifProperty =
        DependencyProperty.RegisterAttached(
            "EstActif",
            typeof(bool),
            typeof(ProprietesStyle),
            new PropertyMetadata(false));

    public static bool GetEstActif(DependencyObject obj) =>
        (bool)obj.GetValue(EstActifProperty);

    public static void SetEstActif(DependencyObject obj, bool value) =>
        obj.SetValue(EstActifProperty, value);

    /// <summary>
    /// Indique si un champ de saisie est en état d'erreur pour colorer sa bordure en rouge.
    /// </summary>
    public static readonly DependencyProperty EnErreurProperty =
        DependencyProperty.RegisterAttached(
            "EnErreur",
            typeof(bool),
            typeof(ProprietesStyle),
            new PropertyMetadata(false));

    public static bool GetEnErreur(DependencyObject obj) =>
        (bool)obj.GetValue(EnErreurProperty);

    public static void SetEnErreur(DependencyObject obj, bool value) =>
        obj.SetValue(EnErreurProperty, value);
}
