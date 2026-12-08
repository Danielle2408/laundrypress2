using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace Laundrypress.App.Helpers;

/// <summary>Déplace le focus à la demande du ViewModel sans placer de logique dans le code-behind de la vue.</summary>
public static class Focalisation
{
    public static readonly DependencyProperty RevisionProperty = DependencyProperty.RegisterAttached(
        "Revision", typeof(int), typeof(Focalisation), new PropertyMetadata(0, RevisionChangee));

    public static void SetRevision(DependencyObject element, int valeur) => element.SetValue(RevisionProperty, valeur);
    public static int GetRevision(DependencyObject element) => (int)element.GetValue(RevisionProperty);

    private static void RevisionChangee(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if ((int)e.NewValue <= (int)e.OldValue || d is not Control controle) return;
        controle.Dispatcher.BeginInvoke(DispatcherPriority.Input, () => { controle.Focus(); Keyboard.Focus(controle); });
    }
}
