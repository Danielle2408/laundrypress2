using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Laundrypress.App.Models;

namespace Laundrypress.App.Services.Pdf;

public sealed class FacturePdf(FactureModele modele, byte[] qrPng, byte[]? logoPng, byte[]? filigranePng) : IDocument
{
    public DocumentMetadata GetMetadata() => new() { Title = $"Facture {modele.NumeroFacture}", Author = modele.NomPressing, Subject = "Facture client" };
    public void Compose(IDocumentContainer document)
    {
        document.Page(page =>
        {
            page.Size(PageSizes.A4); page.Margin(36); page.DefaultTextStyle(x => x.FontSize(9).FontColor(CouleursPdf.Anthracite));
            if (filigranePng is not null) page.Background().Image(filigranePng).FitArea();
            page.Header().Element(Entete);
            page.Content().PaddingVertical(16).Column(col =>
            {
                col.Spacing(12);
                col.Item().Row(row => { row.RelativeItem().Element(Client); row.ConstantItem(12); row.RelativeItem().Element(Commande); });
                col.Item().Element(TableLignes);
                col.Item().AlignRight().Width(235).Element(Totaux);
                if (modele.Paiements.Count > 0) col.Item().Element(Paiements);
                col.Item().PaddingTop(10).Row(row =>
                {
                    row.ConstantItem(100).Column(q => { q.Item().Width(90).Image(qrPng); q.Item().AlignCenter().Text("Scannez pour retrouver votre commande").FontSize(7); q.Item().AlignCenter().Text(modele.NumeroFacture).FontSize(8).Bold(); });
                    row.ConstantItem(14);
                    row.RelativeItem().Column(c => { if (!string.IsNullOrWhiteSpace(modele.Conditions)) c.Item().Text(modele.Conditions); if (!string.IsNullOrWhiteSpace(modele.MentionLegale)) c.Item().PaddingTop(4).Text(modele.MentionLegale); });
                });
            });
            page.Footer().AlignCenter().Text(t => { t.Span($"{modele.NomPressing} — "); if (!string.IsNullOrWhiteSpace(modele.Niu)) t.Span($"NIU {modele.Niu} — "); t.Span("Page "); t.CurrentPageNumber(); t.Span(" / "); t.TotalPages(); });
        });
    }

    private void Entete(IContainer c) => c.Row(r =>
    {
        r.ConstantItem(58).Height(58).Element(x => { if (logoPng is null) x.Text("LP").Bold(); else x.Image(logoPng).FitArea(); });
        r.RelativeItem().PaddingLeft(10).Column(x => { x.Item().Text(modele.NomPressing).FontSize(14).Bold(); Texte(x, modele.Adresse); Texte(x, modele.Telephone); Texte(x, modele.Email); Texte(x, string.IsNullOrWhiteSpace(modele.Niu) ? "" : $"NIU {modele.Niu.Trim()}"); Texte(x, string.IsNullOrWhiteSpace(modele.Rccm) ? "" : $"RCCM {modele.Rccm.Trim()}"); });
        r.ConstantItem(235).Column(x =>
        {
            x.Item().AlignRight().Text("FACTURE").FontSize(20).Bold().FontColor(CouleursPdf.OrangeFonce);
            x.Item().AlignRight().Text($"Facture N° {modele.NumeroFacture}").Bold();
            x.Item().AlignRight().Text($"Émise le {modele.DateEmission}");
            x.Item().AlignRight().PaddingTop(4).Text(modele.StatutPaiement).Bold().FontColor(modele.StatutPaiement switch { "Payée" => CouleursPdf.Succes, "Annulée" => CouleursPdf.Danger, "Acompte versé" => CouleursPdf.OrangeFonce, _ => CouleursPdf.GrisMoyen });
        });
    });

    private void Client(IContainer c) => c.Border(1).BorderColor(CouleursPdf.GrisClair).Padding(10).Column(x => { x.Item().Text("Facturé à").Bold().FontColor(CouleursPdf.OrangeFonce); x.Item().Text(modele.ClientNom).Bold(); Texte(x, modele.ClientTelephone); });
    private void Commande(IContainer c) => c.Border(1).BorderColor(CouleursPdf.GrisClair).Padding(10).Column(x => { x.Item().Text("Détails de la commande").Bold().FontColor(CouleursPdf.OrangeFonce); x.Item().Text($"Dépôt : {modele.DateDepot}"); x.Item().Text($"Prévue : {modele.DatePrevue}"); if (modele.Urgente) x.Item().Text("Commande urgente").Bold(); });

    private void TableLignes(IContainer c) => c.Table(t =>
    {
        t.ColumnsDefinition(col => { col.RelativeColumn(5); col.RelativeColumn(1); col.RelativeColumn(2); col.RelativeColumn(2); });
        t.Header(h => { foreach (var label in new[] { "Désignation", "Qté", "Prix unitaire", "Montant" }) h.Cell().Background(CouleursPdf.Anthracite).Padding(6).Text(label).FontColor(CouleursPdf.Blanc).Bold(); });
        foreach (var (l, i) in modele.Lignes.Select((l, i) => (l, i)))
        {
            var fond = i % 2 == 0 ? CouleursPdf.GrisClair : CouleursPdf.Blanc;
            t.Cell().Background(fond).Padding(6).Column(x => { x.Item().Text(l.Designation); if (!string.IsNullOrWhiteSpace(l.Detail)) x.Item().Text(l.Detail).FontSize(8).FontColor(CouleursPdf.GrisMoyen); });
            t.Cell().Background(fond).Padding(6).AlignRight().Text(l.Quantite.ToString());
            t.Cell().Background(fond).Padding(6).AlignRight().Text(l.PrixUnitaire);
            t.Cell().Background(fond).Padding(6).AlignRight().Text(l.Montant);
        }
    });

    private void Totaux(IContainer c) => c.Border(1).BorderColor(CouleursPdf.GrisClair).Padding(10).Column(x =>
    {
        x.Spacing(3);
        if (modele.SousTotal is not null) x.Item().Row(r => { r.RelativeItem().Text("Sous-total").FontColor(CouleursPdf.GrisMoyen); r.AutoItem().Text(modele.SousTotal).FontColor(CouleursPdf.GrisMoyen); });
        if (modele.Urgente) x.Item().Text("Supplément urgence appliqué").FontSize(8).FontColor(CouleursPdf.OrangeFonce);
        if (modele.Remise is not null) x.Item().Text(modele.Remise).FontSize(8).FontColor(CouleursPdf.Succes);
        x.Item().PaddingTop(2).Row(r => { r.RelativeItem().Text("TOTAL").Bold().FontColor(CouleursPdf.OrangeFonce); r.AutoItem().Text(modele.Total).Bold().FontColor(CouleursPdf.OrangeFonce); });
        x.Item().Row(r => { r.RelativeItem().Text("Déjà payé"); r.AutoItem().Text(modele.DejaPaye); });
        x.Item().Row(r => { r.RelativeItem().Text("Reste à payer").Bold(); r.AutoItem().Text(modele.ResteAPayer).Bold(); });
    });

    private void Paiements(IContainer c) => c.Border(1).BorderColor(CouleursPdf.GrisClair).Padding(10).Column(x => { x.Spacing(2); x.Item().Text($"Paiements reçus ({modele.Paiements.Count})").Bold().FontColor(CouleursPdf.OrangeFonce); foreach (var p in modele.Paiements) x.Item().Row(r => { r.RelativeItem().Text($"{p.Date} — {p.Mode}"); r.AutoItem().Text(p.Montant); }); });
    private static void Texte(ColumnDescriptor c, string? v) { if (!string.IsNullOrWhiteSpace(v)) c.Item().Text(v); }
}
