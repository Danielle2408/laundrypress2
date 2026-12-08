using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;
using Laundrypress.App.Helpers;
using Laundrypress.App.Services;

namespace Laundrypress.App.Views;

/// <summary>Aperçu modal d'un ticket à partir d'une fabrique qui fournit aussi un document d'impression neuf.</summary>
public partial class TicketApercuWindow : Window
{
    private readonly Func<FlowDocument> _fabriqueDocument;

    public TicketApercuWindow(Func<FlowDocument> fabriqueDocument, string titre)
    {
        ArgumentNullException.ThrowIfNull(fabriqueDocument);
        InitializeComponent();
        _fabriqueDocument = fabriqueDocument;
        Title = titre;
        TexteTitre.Text = titre;
        LecteurTicket.Document = _fabriqueDocument();
        Loaded += (_, _) => Animations.FadeIn(Carte, 200);
    }

    private void Imprimer_Click(object sender, RoutedEventArgs e)
    {
        var resultat = ImpressionService.Imprimer(_fabriqueDocument, Title);
        if (resultat.Etat == EtatImpression.Imprime) NotificationService.Succes(resultat.Message);
        else if (resultat.Etat == EtatImpression.Erreur) NotificationService.Erreur(resultat.Message);
    }

    private void Fermer_Click(object sender, RoutedEventArgs e) => Close();
    private void Fenetre_PreviewKeyDown(object sender, KeyEventArgs e)
    { if (e.Key == Key.Escape) { Close(); e.Handled = true; } }
}
