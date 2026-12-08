using Laundrypress.App.Data;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Services;
using Laundrypress.App.Services.Pdf;
using System.Windows.Media.Imaging;
using Laundrypress.App.Services.Scan;
using QRCoder;
using Xunit;

namespace Laundrypress.Tests;

public sealed class FactureQrTests
{
    [Fact]
    public void ChargeQrEstStableSigneeEtSansDonneePersonnelle()
    {
        var charge = QrFactureHelper.ConstruireCharge("PR-20261201-0001", 12500m, "cle-test");
        Assert.Equal(charge, QrFactureHelper.ConstruireCharge("PR-20261201-0001", 12500m, "cle-test"));
        Assert.NotEqual(charge, QrFactureHelper.ConstruireCharge("PR-20261201-0002", 12500m, "cle-test"));
        Assert.NotEqual(charge, QrFactureHelper.ConstruireCharge("PR-20261201-0001", 12501m, "cle-test"));
        Assert.NotEqual(charge, QrFactureHelper.ConstruireCharge("PR-20261201-0001", 12500m, "autre-cle"));
        Assert.DoesNotContain("telephone", charge, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("client", charge, StringComparison.OrdinalIgnoreCase);
        var qr = QrFactureHelper.Analyser(charge);
        Assert.Equal(FormatQrFacture.Ligne, qr.Format);
        Assert.True(QrFactureHelper.VerifierCode(qr.Ticket!, qr.Total!.Value, qr.Code!, "cle-test"));
        Assert.False(QrFactureHelper.VerifierCode(qr.Ticket!, qr.Total.Value, qr.Code!, "mauvaise-cle"));
        Assert.Equal(FormatQrFacture.Inconnu, QrFactureHelper.Analyser("texte quelconque").Format);
        Assert.Equal(FormatQrFacture.Inconnu, QrFactureHelper.Analyser("LAUNDRYPRESS|FACTURE|PR-20261201-0001|5|ABC").Format);
    }

    [Theory]
    [InlineData("https://exemple.test/facture", "?t=")]
    [InlineData("https://exemple.test/facture?source=web", "&t=")]
    public void ChargeQrLienConserveLeTotalEtEstValide(string url, string separateur)
    {
        var charge = QrFactureHelper.ConstruireCharge("PR-20261201-0001", 4500m, "cle-test", url);
        Assert.Contains(separateur, charge);
        var resultat = QrFactureHelper.Analyser(charge);
        Assert.Equal(FormatQrFacture.Lien, resultat.Format);
        Assert.Equal(4500m, resultat.Total);
        Assert.True(ValidationScan.Evaluer(charge, "cle-test").Accepte);
        Assert.Equal("QR code non authentique : code de vérification invalide", ValidationScan.Evaluer(charge.Replace("0001", "0002"), "cle-test").Message);
        Assert.Equal("Ce QR code n'est pas une facture Laundrypress", ValidationScan.Evaluer("pas un QR", "cle-test").Message);
    }

    [Fact]
    public void ParametresFactureSontValidesEtRespectentLesLongueurs()
    {
        var p = new ParametresPressing { Email = "pas-un-email", UrlFacture = "ftp://exemple.test", Niu = new string('N', 31) };
        var erreurs = p.Valider();
        Assert.Contains(nameof(ParametresPressing.Email), erreurs.Keys);
        Assert.Contains(nameof(ParametresPressing.UrlFacture), erreurs.Keys);
        Assert.Contains(nameof(ParametresPressing.Niu), erreurs.Keys);
        p.Email = ""; p.UrlFacture = "https://exemple.test/facture"; p.Niu = "";
        Assert.Empty(p.Valider());
    }

    [Fact]
    public async Task SecretQrEstCreeUneFoisEtMisEnCache()
    {
        var depot = new FauxParametres();
        var service = new QrSecretService(depot);
        var resultats = await Task.WhenAll(service.ObtenirAsync(), service.ObtenirAsync(), service.ObtenirAsync());
        Assert.All(resultats, r => Assert.True(r.Succes));
        Assert.Single(resultats.Select(r => r.Valeur).Distinct());
        Assert.Equal(1, depot.Ecritures);
        Assert.Equal(32, Convert.FromBase64String(resultats[0].Valeur!).Length);
        Assert.DoesNotContain("secret", typeof(ParametresPressing).GetProperties().Select(p => p.Name), StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void ModeleFactureEtPdfAcceptentSoixanteLignesEtPaiements()
    {
        QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
        var detail = new DetailCommande
        {
            Commande = new CommandeListeItem { Id = 4, NumeroTicket = "PR-20261201-0001", ClientNom = new string('A', 120), ClientTelephone = "+237 600000000", DateDepot = new(2026, 12, 1), DatePrevue = new(2026, 12, 4), Statut = StatutCommande.EnTraitement, MontantTotal = 60000, MontantPaye = 10000, Urgent = true, RemisePourcent = 10 },
            Lignes = Enumerable.Range(0, 60).Select(_ => new LigneCommandeDetail { Quantite = 1, TypeVetementNom = "Chemise", ServiceNom = "Lavage", PrixUnitaire = 1000 }).ToList()
        };
        var paiements = new[] { new PaiementDetail { Id = 2, Montant = 5000, DatePaiement = DateTime.Now, Mode = ModePaiement.Especes }, new PaiementDetail { Id = 3, Montant = 5000, DatePaiement = DateTime.Now.AddMinutes(1), Mode = ModePaiement.MobileMoney } };
        var p = new ParametresPressing { JoursAbandon = 18, RemiseFidelitePourcent = 10 };
        var modele = FactureService.ConstruireModele(detail, paiements, p, "cle-test", new DateTime(2026, 12, 7));
        Assert.Equal(60, modele.Lignes.Count);
        Assert.Equal("Acompte versé", modele.StatutPaiement);
        Assert.Equal(2, modele.Paiements.Count);
        Assert.Contains("18 jours", modele.Conditions);
        Assert.Contains("Commande urgente", modele.Urgente ? "Commande urgente" : "");
        var pdf = ThreadSta.ExecuterEnStaSynchrone(() => FactureService.GenererPdf(modele, inclureFiligrane: false));
        Assert.StartsWith("%PDF-", System.Text.Encoding.ASCII.GetString(pdf.Octets, 0, 5));
        Assert.True(pdf.Octets.Length > 10_000);
        Assert.StartsWith("Facture_PR-", pdf.NomFichier);
    }

    [Fact]
    public void UneFactureUniqueContientToutesLesLignesEtLesLibellesPersonnalises()
    {
        var detail=new DetailCommande
        {
            Commande=new CommandeListeItem{NumeroTicket="PR-TEST",DateDepot=DateTime.Today,DatePrevue=DateTime.Today.AddDays(2),Statut=StatutCommande.Recu,MontantTotal=1500},
            Lignes=[new LigneCommandeDetail{Quantite=1,TypeVetementNom="Chemise",ServiceNom="Lavage",PrixUnitaire=500},new LigneCommandeDetail{Quantite=1,TypeVetementNom="Robe de soirée",ServiceNom="Repassage",PrixUnitaire=1000}]
        };
        var modele=FactureService.ConstruireModele(detail,[],new ParametresPressing(),"secret-test",DateTime.Today);
        Assert.Equal(2,modele.Lignes.Count);
        Assert.Contains(modele.Lignes,l=>l.Designation.Contains("Chemise"));
        Assert.Contains(modele.Lignes,l=>l.Designation.Contains("Robe de soirée"));
    }

    [Theory]
    [InlineData(StatutCommande.Recu, 0, "À payer")]
    [InlineData(StatutCommande.EnTraitement, 250, "Acompte versé")]
    [InlineData(StatutCommande.Pret, 1000, "Payée")]
    [InlineData(StatutCommande.Annule, 0, "Annulée")]
    public void ModeleCalculeLesQuatreStatutsDePaiement(StatutCommande statut, decimal montantPaye, string attendu)
    {
        var detail = new DetailCommande { Commande = new CommandeListeItem { NumeroTicket = "PR-20261201-0001", DateDepot = DateTime.Today, DatePrevue = DateTime.Today.AddDays(2), Statut = statut, MontantTotal = 1000, MontantPaye = montantPaye } };
        var modele = FactureService.ConstruireModele(detail, [], new ParametresPressing(), "cle-test", DateTime.Today);
        Assert.Equal(attendu, modele.StatutPaiement);
        Assert.Empty(modele.Paiements);
        Assert.Equal(string.Empty, modele.Email);
        Assert.Equal(string.Empty, modele.Niu);
        Assert.Equal(string.Empty, modele.Rccm);
        Assert.Equal(string.Empty, modele.MentionLegale);
    }

    [Fact]
    public void FiligranePngEstPetitCacheEtRestePale()
    {
        var resultat = ThreadSta.ExecuterEnStaSynchrone(() =>
        {
            var premier = FiligraneHelper.ObtenirPng(240);
            var second = FiligraneHelper.ObtenirPng(240);
            using var flux = new MemoryStream(premier);
            var bitmap = new PngBitmapDecoder(flux, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0];
            var pixels = new byte[bitmap.PixelWidth * bitmap.PixelHeight * 4];
            bitmap.CopyPixels(pixels, bitmap.PixelWidth * 4, 0);
            var alpha = pixels.Where((_, index) => index % 4 == 3).Max();
            return (ReferenceEquals(premier, second), bitmap.PixelWidth, bitmap.PixelHeight, alpha);
        });
        Assert.True(resultat.Item1);
        Assert.Equal(240, resultat.PixelWidth);
        Assert.Equal(240, resultat.PixelHeight);
        Assert.InRange(resultat.alpha, 0, 31);
    }

    [Fact]
    public void CouleursPdfCorrespondentAuxRessourcesXaml()
    {
        var chemin = Path.Combine(RacineDepot.Trouver(), "Laundrypress.App", "Resources", "Couleurs.xaml");
        var texte = File.ReadAllText(chemin);
        Assert.Contains($"CouleurPrimaire\">#{CouleursPdf.Orange}", texte);
        Assert.Contains($"CouleurPrimaireAnneau\">#{CouleursPdf.OrangeFonce}", texte);
        Assert.Contains($"CouleurMenuFond\">#{CouleursPdf.Anthracite}", texte);
        Assert.Contains($"CouleurFondApp\">#{CouleursPdf.GrisClair}", texte);
        Assert.Contains($"CouleurSucces\">#{CouleursPdf.Succes}", texte);
        Assert.Contains($"CouleurDanger\">#{CouleursPdf.Danger}", texte);
    }

    [Fact]
    public void DecodeurQrLitUneImageReelleEtIgnoreLesOctetsInvalides()
    {
        using var createur = new QRCodeGenerator();
        using var donnees = createur.CreateQrCode("LAUNDRYPRESS|FACTURE|PR-20261201-0001|1000|ABCDEF12", QRCodeGenerator.ECCLevel.Q);
        var image = new PngByteQRCode(donnees).GetGraphic(12);
        var decodeur = new DecodeurQrImage();
        Assert.Equal("LAUNDRYPRESS|FACTURE|PR-20261201-0001|1000|ABCDEF12", decodeur.Decoder(image));
        Assert.Null(decodeur.Decoder([1, 2, 3, 4]));
    }

    [Theory]
    [InlineData("PR-20261201-0001", "Facture_PR-20261201-0001.pdf")]
    [InlineData("   ", "Facture_Commande.pdf")]
    [InlineData(null, "Facture_Commande.pdf")]
    [InlineData("PR/2026:01", "Facture_PR_2026_01.pdf")]
    public void ConstruireNomFichier_NettoieEtFournitUnNomParDefaut(string? numero, string attendu) =>
        Assert.Equal(attendu, FactureService.ConstruireNomFichier(numero));

    private sealed class FauxParametres : IParametreRepository
    {
        private readonly Dictionary<string, string> _valeurs = new();
        public int Ecritures { get; private set; }
        public Dictionary<string, string> ObtenirTous() => new(_valeurs);
        public string? Obtenir(string cle) => _valeurs.GetValueOrDefault(cle);
        public void Definir(string cle, string valeur) { Ecritures++; _valeurs[cle] = valeur; }
        public void DefinirPlusieurs(IDictionary<string, string> paires) { foreach (var p in paires) Definir(p.Key, p.Value); }
    }
}
