using System.Windows;
using Laundrypress.App.Views;

namespace Laundrypress.App.Services;

/// <summary>
/// Affiche des boîtes de dialogue personnalisées cohérentes avec la charte Laundrypress.
/// Remplace intégralement le MessageBox système de Windows.
/// </summary>
public static class MessageService
{
    /// <summary>Demande un texte dans un dialogue conforme au thème de l'application.</summary>
    public static string? DemanderTexte(string question, string titre = "Saisie", bool obligatoire = false,
        string? indication = null, bool plusieursLignes = false)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is not null && !dispatcher.CheckAccess())
            return dispatcher.Invoke(() => DemanderTexte(question, titre, obligatoire, indication, plusieursLignes));
        var principale = Application.Current?.MainWindow;
        var fenetre = new SaisieTexteWindow(question, titre, obligatoire, indication, plusieursLignes);
        if (principale is { IsVisible: true } && principale != fenetre)
        { fenetre.Owner = principale; fenetre.WindowStartupLocation = WindowStartupLocation.CenterOwner; }
        else fenetre.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        return fenetre.ShowDialog() == true ? fenetre.TexteValide : null;
    }

    /// <summary>
    /// Affiche un message d'information modal.
    /// </summary>
    public static void Info(string message, string titre = "Information")
    {
        Afficher(TypeMessageDialog.Info, message, titre, "OK", null);
    }

    /// <summary>
    /// Affiche un message d'erreur modal.
    /// </summary>
    public static void Erreur(string message, string titre = "Erreur")
    {
        Afficher(TypeMessageDialog.Erreur, message, titre, "OK", null);
    }

    /// <summary>
    /// Demande une confirmation à l'utilisateur et renvoie vrai s'il valide.
    /// </summary>
    public static bool Confirmer(
        string question,
        string titre = "Confirmation",
        string texteOui = "Oui",
        string texteNon = "Non")
    {
        return Afficher(TypeMessageDialog.Confirmation, question, titre, texteOui, texteNon);
    }

    private static bool Afficher(
        TypeMessageDialog type,
        string message,
        string titre,
        string texteOui,
        string? texteNon)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is not null && !dispatcher.CheckAccess())
        {
            return dispatcher.Invoke(() => AfficherSurThreadUi(type, message, titre, texteOui, texteNon));
        }

        return AfficherSurThreadUi(type, message, titre, texteOui, texteNon);
    }

    private static bool AfficherSurThreadUi(
        TypeMessageDialog type,
        string message,
        string titre,
        string texteOui,
        string? texteNon)
    {
        // On lit MainWindow avant de créer le dialogue (WPF l'assignerait sinon automatiquement)
        var principale = Application.Current?.MainWindow;
        var fenetre = new MessageDialogWindow(type, message, titre, texteOui, texteNon);

        // On ne rattache Owner que si la fenêtre principale est déjà visible,
        // sinon WPF lève une InvalidOperationException au démarrage.
        if (principale is not null && principale != fenetre && principale.IsVisible)
        {
            fenetre.Owner = principale;
            fenetre.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }
        else
        {
            fenetre.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        return fenetre.ShowDialog() == true;
    }
}
