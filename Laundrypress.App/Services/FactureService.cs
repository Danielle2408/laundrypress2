using System.Diagnostics;
using System.IO;
using QRCoder;
using QuestPDF.Fluent;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Services.Pdf;

namespace Laundrypress.App.Services;

public sealed record FichierFacture(byte[] Octets, string NomFichier);

/// <summary>Construit les données de facture et coordonne PDF, QR signé et sauvegarde.</summary>
public sealed class FactureService
{
    private readonly CommandeService _commandes;
    private readonly PaiementService _paiements;
    private readonly IParametresService _parametres;
    private readonly QrSecretService _secret;
    private readonly Func<bool> _autorise;
    private readonly Func<DateTime> _horloge;

    public FactureService(CommandeService commandes, PaiementService paiements, IParametresService parametres,
        QrSecretService secret, Func<bool> autorise, Func<DateTime>? horloge = null)
    {
        _commandes = commandes; _paiements = paiements; _parametres = parametres; _secret = secret;
        _autorise = autorise; _horloge = horloge ?? (() => DateTime.Now);
    }

    public static FactureModele ConstruireModele(DetailCommande detail, IReadOnlyList<PaiementDetail> paiements,
        ParametresPressing parametres, string secretQr) => ConstruireModele(detail, paiements, parametres, secretQr, DateTime.Now);

    public static FactureModele ConstruireModele(DetailCommande detail, IReadOnlyList<PaiementDetail> paiements,
        ParametresPressing parametres, string secretQr, DateTime dateEmission)
    {
        ArgumentNullException.ThrowIfNull(detail); ArgumentNullException.ThrowIfNull(paiements); ArgumentNullException.ThrowIfNull(parametres);
        var c = detail.Commande;
        var sousTotal = detail.Lignes.Sum(l => l.SousTotal);
        var fidelite = c.RemisePourcent > 0 && c.RemisePourcent == parametres.RemiseFidelitePourcent;
        var remise = c.RemisePourcent > 0
            ? (fidelite ? $"Remise de fidélité -{c.RemisePourcent:0.##} %" : $"Remise -{c.RemisePourcent:0.##} %")
            : null;
        var statut = c.Statut == StatutCommande.Annule ? "Annulée"
            : c.MontantPaye >= c.MontantTotal ? "Payée"
            : c.MontantPaye > 0 ? "Acompte versé" : "À payer";
        var code = QrFactureHelper.ConstruireCharge(c.NumeroTicket, c.MontantTotal, secretQr, parametres.UrlFacture);
        return new FactureModele
        {
            NomPressing = parametres.NomPressing, Adresse = parametres.Adresse, Telephone = parametres.Telephone,
            Email = parametres.Email, Niu = parametres.Niu, Rccm = parametres.Rccm, MentionLegale = parametres.MentionLegale,
            NumeroFacture = c.NumeroTicket, DateEmission = FormatDate.Complet(DateTime.SpecifyKind(dateEmission, DateTimeKind.Unspecified)),
            DateDepot = FormatDate.Complet(c.DateDepot), DatePrevue = FormatDate.Court(c.DatePrevue),
            ClientNom = c.ClientNom, ClientTelephone = TelephoneHelper.Formater(c.ClientTelephone),
            Lignes = detail.Lignes.Select(l => new FactureLigneModele(
                $"{l.Quantite} × {l.TypeVetementNom} — {l.ServiceNom}",
                Joindre(l.Couleur, l.Remarque), l.Quantite, MonnaieHelper.Formater(l.PrixUnitaire, parametres.Devise),
                MonnaieHelper.Formater(l.SousTotal, parametres.Devise))).ToArray(),
            SousTotal = c.Urgent || c.RemisePourcent > 0 ? MonnaieHelper.Formater(sousTotal, parametres.Devise) : null,
            Urgente = c.Urgent, Remise = remise, Total = MonnaieHelper.Formater(c.MontantTotal, parametres.Devise),
            DejaPaye = MonnaieHelper.Formater(c.MontantPaye, parametres.Devise),
            ResteAPayer = MonnaieHelper.Formater(c.ResteAPayer, parametres.Devise), StatutPaiement = statut,
            Paiements = paiements.OrderBy(p => p.DatePaiement).ThenBy(p => p.Id)
                .Select(p => new FacturePaiementModele(FormatDate.Complet(p.DatePaiement), p.Mode.Libelle(), MonnaieHelper.Formater(p.Montant, parametres.Devise))).ToArray(),
            Conditions = $"Les vêtements non retirés après {parametres.JoursAbandon} jours ne sont plus sous la responsabilité de l'établissement. Merci de votre confiance.",
            ChargeQr = code
        };
    }

    public async Task<ResultatOperation<FichierFacture?>> GenererPdfAsync(int commandeId)
    {
        if (!_autorise()) return new(false, "Accès refusé");
        try
        {
            var detail = await _commandes.ObtenirDetailAsync(commandeId);
            if (!detail.Succes || detail.Valeur is null) return new(false, detail.Message);
            var paiements = await _paiements.ObtenirPaiementsAsync(commandeId);
            if (!paiements.Succes || paiements.Valeur is null) return new(false, paiements.Message);
            var secret = await _secret.ObtenirAsync();
            if (!secret.Succes || secret.Valeur is null) return new(false, secret.Message);
            var modele = ConstruireModele(detail.Valeur, paiements.Valeur, _parametres.Courants, secret.Valeur, _horloge());
            var fichier = await Task.Run(() => GenererPdf(modele));
            return new(true, string.Empty, fichier);
        }
        catch (Exception ex)
        {
            Journal.Erreur("Génération de la facture PDF impossible", ex);
            return new(false, ErreurBaseHelper.Message(ex));
        }
    }

    public static FichierFacture GenererPdf(FactureModele modele, bool inclureFiligrane = true)
    {
            ArgumentNullException.ThrowIfNull(modele);
            byte[] qr;
            using (var generator = new QRCodeGenerator())
            using (var data = generator.CreateQrCode(modele.ChargeQr, QRCodeGenerator.ECCLevel.Q))
                qr = new PngByteQRCode(data).GetGraphic(12);
            byte[]? logo = null, filigrane = null;
            try { logo = FiligraneHelper.ObtenirLogoPetit(); if (inclureFiligrane) filigrane = FiligraneHelper.ObtenirPng(); }
            catch (Exception ex) { Journal.Erreur("Le filigrane de facture n'a pas pu être généré", ex); }
            var pdf = new FacturePdf(modele, qr, logo, filigrane).GeneratePdf();
            return new(pdf, ConstruireNomFichier(modele.NumeroFacture));
    }

    public static string ConstruireNomFichier(string? numeroFacture)
    {
        var propre = string.IsNullOrWhiteSpace(numeroFacture) ? "Commande" : NettoyerNom(numeroFacture.Trim());
        return $"Facture_{propre}.pdf";
    }

    public async Task<ResultatOperation<string?>> SauvegarderAsync(int commandeId, string? chemin = null)
    {
        var resultat = await GenererPdfAsync(commandeId);
        if (!resultat.Succes || resultat.Valeur is null) return new(false, resultat.Message);
        try
        {
            chemin ??= Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Laundrypress", "Factures", resultat.Valeur.NomFichier);
            var dossier = Path.GetDirectoryName(chemin);
            if (!string.IsNullOrWhiteSpace(dossier)) Directory.CreateDirectory(dossier);
            await File.WriteAllBytesAsync(chemin, resultat.Valeur.Octets);
            try { Process.Start(new ProcessStartInfo(chemin) { UseShellExecute = true }); }
            catch (Exception ex) { Journal.Erreur("Ouverture de la facture PDF impossible", ex); return new(true, "Facture enregistrée, mais aucun lecteur PDF n'a pu l'ouvrir.", chemin); }
            return new(true, "Facture enregistrée.", chemin);
        }
        catch (Exception ex) { Journal.Erreur("Enregistrement de la facture PDF impossible", ex); return new(false, "Impossible d'enregistrer la facture à cet emplacement."); }
    }

    public static void OuvrirDossier(string? chemin)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(chemin)) return;
            var dossier = Path.GetDirectoryName(chemin);
            if (!string.IsNullOrWhiteSpace(dossier)) Process.Start(new ProcessStartInfo(dossier) { UseShellExecute = true });
        }
        catch (Exception ex) { Journal.Erreur("Ouverture du dossier des factures impossible", ex); NotificationService.Erreur("Impossible d'ouvrir le dossier des factures."); }
    }

    private static string NettoyerNom(string valeur) => string.Concat(valeur.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
    private static string? Joindre(params string?[] valeurs) { var texte = string.Join(" · ", valeurs.Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v!.Trim())); return texte.Length == 0 ? null : texte; }
}
