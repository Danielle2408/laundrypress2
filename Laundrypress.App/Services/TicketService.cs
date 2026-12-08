using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;

namespace Laundrypress.App.Services;

/// <summary>Transforme les données d'une commande en données de ticket, puis en document imprimable.</summary>
public static class TicketService
{
    public static TicketModele ConstruireModele(DetailCommande detail, ParametresPressing parametres)
    {
        ArgumentNullException.ThrowIfNull(detail);
        ArgumentNullException.ThrowIfNull(parametres);

        var commande = detail.Commande;
        var devise = parametres.Devise;
        var lignes = detail.Lignes.Select(ligne => new LigneTicketModele(
            $"{ligne.Quantite} × {ligne.TypeVetementNom} — {ligne.ServiceNom}",
            JoindreDetails(ligne.Couleur, ligne.Remarque),
            MonnaieHelper.Formater(ligne.SousTotal, devise))).ToList();
        var sousTotal = detail.Lignes.Sum(ligne => ligne.SousTotal);
        var remiseFidelite = commande.RemisePourcent > 0m
            && commande.RemisePourcent == parametres.RemiseFidelitePourcent;

        return new TicketModele
        {
            NomPressing = parametres.NomPressing,
            Adresse = parametres.Adresse,
            Telephone = parametres.Telephone,
            NumeroTicket = commande.NumeroTicket,
            DateDepotTexte = FormatDate.Complet(commande.DateDepot),
            ClientNom = commande.ClientNom,
            ClientTelephone = TelephoneHelper.Formater(commande.ClientTelephone),
            Lignes = lignes,
            SousTotalTexte = commande.Urgent || commande.RemisePourcent > 0m ? MonnaieHelper.Formater(sousTotal, devise) : null,
            Urgent = commande.Urgent,
            RemisePourcent = commande.RemisePourcent,
            TexteRemise = commande.RemisePourcent <= 0m
                ? string.Empty
                : remiseFidelite
                    ? $"Remise de fidélité -{commande.RemisePourcent:0.##} %"
                    : $"Remise -{commande.RemisePourcent:0.##} %",
            TotalTexte = MonnaieHelper.Formater(commande.MontantTotal, devise),
            PayeTexte = MonnaieHelper.Formater(commande.MontantPaye, devise),
            ResteTexte = MonnaieHelper.Formater(commande.ResteAPayer, devise),
            DatePrevueTexte = FormatDate.Court(commande.DatePrevue),
            Remarque = detail.Remarque,
            MessageBas = "Merci de votre confiance"
        };
    }

    /// <summary>Crée un FlowDocument neuf à chaque appel pour qu'aperçu et impression restent indépendants.</summary>
    public static FlowDocument GenererFlowDocument(TicketModele modele)
    {
        ArgumentNullException.ThrowIfNull(modele);
        var document = new FlowDocument
        {
            PageWidth = 302,
            PagePadding = new Thickness(12),
            ColumnWidth = double.MaxValue,
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 12,
            Foreground = Brushes.Black
        };

        AjouterParagraphe(document, modele.NomPressing, true, 15, TextAlignment.Center);
        if (!string.IsNullOrWhiteSpace(modele.Adresse)) AjouterParagraphe(document, modele.Adresse, false, 10, TextAlignment.Center);
        if (!string.IsNullOrWhiteSpace(modele.Telephone)) AjouterParagraphe(document, modele.Telephone, false, 10, TextAlignment.Center);
        AjouterSeparateur(document);
        AjouterParagraphe(document, modele.NumeroTicket, true, 16, TextAlignment.Center);
        AjouterParagraphe(document, modele.DateDepotTexte, false, 10, TextAlignment.Center);
        AjouterParagraphe(document, modele.ClientNom, true, 12);
        if (!string.IsNullOrWhiteSpace(modele.ClientTelephone)) AjouterParagraphe(document, modele.ClientTelephone, false, 10);
        AjouterSeparateur(document);

        if (modele.SousTotalTexte is not null) AjouterLigneMontant(document, "Sous-total", modele.SousTotalTexte);
        if (modele.Urgent) AjouterParagraphe(document, "Commande urgente", true);
        foreach (var ligne in modele.Lignes)
        {
            AjouterLigneMontant(document, ligne.Libelle, ligne.MontantTexte);
            if (!string.IsNullOrWhiteSpace(ligne.Detail)) AjouterParagraphe(document, $"  {ligne.Detail}", false, 9);
        }
        if (!string.IsNullOrWhiteSpace(modele.TexteRemise)) AjouterParagraphe(document, modele.TexteRemise, false);
        AjouterSeparateur(document);
        AjouterLigneMontant(document, "TOTAL", modele.TotalTexte, true);
        AjouterLigneMontant(document, "Payé", modele.PayeTexte);
        AjouterLigneMontant(document, "Reste à payer", modele.ResteTexte, true);
        AjouterSeparateur(document);
        AjouterParagraphe(document, $"Date prévue : {modele.DatePrevueTexte}", true);
        if (!string.IsNullOrWhiteSpace(modele.Remarque))
        {
            AjouterSeparateur(document);
            AjouterParagraphe(document, "Remarque", true);
            AjouterParagraphe(document, modele.Remarque, false);
        }
        AjouterSeparateur(document);
        AjouterParagraphe(document, modele.MessageBas, true, 11, TextAlignment.Center);
        return document;
    }

    private static void AjouterLigneMontant(FlowDocument document, string libelle, string montant, bool gras = false)
    {
        var table = new Table { CellSpacing = 0, Margin = new Thickness(0, 1, 0, 1) };
        table.Columns.Add(new TableColumn { Width = new GridLength(1, GridUnitType.Star) });
        table.Columns.Add(new TableColumn { Width = GridLength.Auto });
        var groupe = new TableRowGroup();
        var ligne = new TableRow();
        var gauche = new TableCell(new Paragraph(new Run(libelle)));
        var droite = new TableCell(new Paragraph(new Run(montant))) { TextAlignment = TextAlignment.Right };
        if (gras) { gauche.FontWeight = FontWeights.Bold; droite.FontWeight = FontWeights.Bold; }
        ligne.Cells.Add(gauche); ligne.Cells.Add(droite); groupe.Rows.Add(ligne); table.RowGroups.Add(groupe);
        document.Blocks.Add(table);
    }

    private static void AjouterParagraphe(FlowDocument document, string texte, bool gras = false, double taille = 11,
        TextAlignment alignement = TextAlignment.Left)
    {
        var paragraphe = new Paragraph(new Run(texte))
        {
            Margin = new Thickness(0, 2, 0, 2),
            FontWeight = gras ? FontWeights.Bold : FontWeights.Normal,
            FontSize = taille,
            TextAlignment = alignement
        };
        document.Blocks.Add(paragraphe);
    }

    private static void AjouterSeparateur(FlowDocument document) =>
        AjouterParagraphe(document, "────────────────────────", false, 9, TextAlignment.Center);

    private static string? JoindreDetails(string? couleur, string? remarque)
    {
        var parties = new[] { couleur?.Trim(), remarque?.Trim() }.Where(s => !string.IsNullOrWhiteSpace(s));
        var resultat = string.Join(" · ", parties);
        return resultat.Length == 0 ? null : resultat;
    }
}
