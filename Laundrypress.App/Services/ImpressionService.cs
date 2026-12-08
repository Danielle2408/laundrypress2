using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using Laundrypress.App.Helpers;

namespace Laundrypress.App.Services;

public enum EtatImpression { Imprime, Annule, Erreur }
public sealed record ResultatImpression(EtatImpression Etat, string Message)
{
    public bool Imprime => Etat == EtatImpression.Imprime;
}

/// <summary>Imprime un document fraîchement créé, réutilisable pour tickets et futurs reçus.</summary>
public static class ImpressionService
{
    public static ResultatImpression Imprimer(Func<FlowDocument> fabrique, string titre)
    {
        ArgumentNullException.ThrowIfNull(fabrique);
        try
        {
            var dialogue = new PrintDialog();
            if (dialogue.ShowDialog() != true)
                return new ResultatImpression(EtatImpression.Annule, "Impression annulée.");
            if (dialogue.PrintQueue is null)
                return new ResultatImpression(EtatImpression.Erreur,
                    "Aucune imprimante disponible. Vous pouvez choisir « Microsoft Print to PDF ».");

            var document = fabrique();
            var paginator = ((IDocumentPaginatorSource)document).DocumentPaginator;
            paginator.PageSize = new Size(Math.Min(dialogue.PrintableAreaWidth, document.PageWidth), dialogue.PrintableAreaHeight);
            dialogue.PrintDocument(paginator, titre);
            return new ResultatImpression(EtatImpression.Imprime, "Ticket imprimé.");
        }
        catch (Exception ex)
        {
            Journal.Erreur("Échec de l'impression du document", ex);
            return new ResultatImpression(EtatImpression.Erreur, "Impossible d'imprimer le document.");
        }
    }
}
