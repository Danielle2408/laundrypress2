using System.Windows;

namespace Laundrypress.Tests;

internal static class WpfTestResources
{
    private static readonly object Verrou = new();
    private static readonly string[] Dictionnaires = ["Couleurs", "Typographie", "Icones", "Boutons", "Champs", "Tableaux", "Divers"];

    public static void Initialiser()
    {
        lock (Verrou)
        {
            var application = Application.Current ?? new Application();
            foreach (var nom in Dictionnaires)
            {
                var uri = new Uri($"/Laundrypress.App;component/Resources/{nom}.xaml", UriKind.Relative);
                if (!application.Resources.MergedDictionaries.Any(x => x.Source == uri))
                    application.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = uri });
            }
        }
    }
}
