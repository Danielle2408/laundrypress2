using System.Data.Common;
using System.Text;
using Laundrypress.App.Data;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Services;
using Xunit;

namespace Laundrypress.Tests;

public sealed class CaisseTests
{
    [Fact]
    public void ResumeJournee_ListeVide_NeDivisePasParZero()
    {
        var resume = ResumeJournee.Calculer(new DateTime(2026, 11, 28), []);
        Assert.Equal(0m, resume.Total);
        Assert.Equal(0, resume.NombrePaiements);
        Assert.Equal(0d, resume.FractionEspeces);
        Assert.Equal(0d, resume.FractionMobileMoney);
        Assert.Equal(0d, resume.FractionCarte);
    }

    [Fact]
    public void ResumeJournee_CalculeLesModesEtFractions()
    {
        var resume = ResumeJournee.Calculer(new DateTime(2026, 11, 28), new[]
        {
            Paiement(1, 1500m, ModePaiement.Especes),
            Paiement(2, 2500m, ModePaiement.MobileMoney),
            Paiement(3, 1000m, ModePaiement.Carte)
        });
        Assert.Equal(5000m, resume.Total);
        Assert.Equal(3, resume.NombrePaiements);
        Assert.Equal(.3d, resume.FractionEspeces, 8);
        Assert.Equal(.5d, resume.FractionMobileMoney, 8);
        Assert.Equal(.2d, resume.FractionCarte, 8);
    }

    [Fact]
    public void ResumeJournee_TotalEgaleToujoursLaListeFournie()
    {
        var paiements = Enumerable.Range(1, 50)
            .Select(i => Paiement(i, i * 125m, (ModePaiement)((i - 1) % 3)))
            .ToArray();
        var resume = ResumeJournee.Calculer(DateTime.Today, paiements);
        Assert.Equal(paiements.Sum(p => p.Montant), resume.Total);
        Assert.Equal(50, resume.NombrePaiements);
        Assert.Equal(1d, ResumeJournee.Calculer(DateTime.Today, [Paiement(1, 99m, ModePaiement.Carte)]).FractionCarte);
    }

    [Fact]
    public void NavigationDate_RespecteLesBornesDuJourCourant()
    {
        var aujourdHui = new DateTime(2026, 11, 29, 18, 30, 0);
        Assert.Equal(new DateTime(2026, 11, 28), NavigationDate.Precedent(aujourdHui));
        Assert.Equal(aujourdHui.Date, NavigationDate.Suivant(aujourdHui.AddDays(-1), aujourdHui));
        Assert.Equal(aujourdHui.Date, NavigationDate.Suivant(aujourdHui, aujourdHui));
        Assert.True(NavigationDate.EstAujourdhui(aujourdHui.AddHours(-4), aujourdHui));
        Assert.Equal(aujourdHui.Date, NavigationDate.Limiter(aujourdHui.AddDays(2), aujourdHui));
    }

    [Fact]
    public void ExportCsvHelper_ProduitLeFormatFrancaisEtEchappeLesChamps()
    {
        var paiement = Paiement(3, 1500m, ModePaiement.Especes);
        paiement.DatePaiement = new DateTime(2026, 11, 28, 14, 30, 0);
        paiement.NumeroTicket = "PR-20261128-0003";
        paiement.ClientNom = "Marie Ngono";
        paiement.UtilisateurNom = "Admin";
        var csv = ExportCsvHelper.Construire([paiement], "FCFA");
        Assert.Equal("Date;Heure;Ticket;Client;Mode;Montant;Caissier\r\n28/11/2026;14:30;PR-20261128-0003;Marie Ngono;Espèces;1500;Admin", csv);
        Assert.Equal("Date;Heure;Ticket;Client;Mode;Montant;Caissier", ExportCsvHelper.Construire([], "FCFA"));

        paiement.ClientNom = "Marie; \"Ngono\"";
        var echappe = ExportCsvHelper.Construire([paiement], "FCFA").Split("\r\n")[1];
        Assert.Contains("\"Marie; \"\"Ngono\"\"\"", echappe);
    }

    [Fact]
    public void ExportCsvHelper_EcrireAjouteUnBomUtf8EtConserveLesAccents()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"caisse-{Guid.NewGuid():N}.csv");
        try
        {
            ExportCsvHelper.Ecrire(chemin, "Client\r\nÉlodie");
            var octets = File.ReadAllBytes(chemin);
            Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, octets[..3]);
            Assert.Equal("Client\r\nÉlodie", new UTF8Encoding(true).GetString(octets[3..]));
        }
        finally { if (File.Exists(chemin)) File.Delete(chemin); }
    }

    [Theory]
    [InlineData(0, 100, 0, 0)]
    [InlineData(0, 100, 0.5, 50)]
    [InlineData(0, 100, 1, 100)]
    [InlineData(10, 20, -1, 10)]
    [InlineData(10, 20, 2, 20)]
    public void Interpolation_InterpoleEtBorneLaProgression(decimal debut, decimal fin, decimal t, decimal attendu) =>
        Assert.Equal(attendu, Interpolation.Interpoler(debut, fin, t));

    [Fact]
    public async Task CaisseService_RefuseSansDroitEtLimiteUneDateFuture()
    {
        var depot = new DepotPaiementsFaux();
        var horloge = new DateTime(2026, 11, 29, 13, 0, 0);
        var refuse = new CaisseService(depot, new ParametresFaux(), () => false, () => horloge);
        Assert.Equal("Accès refusé", (await refuse.ObtenirResumeJourneeAsync(horloge)).Message);

        var service = new CaisseService(depot, new ParametresFaux(), () => true, () => horloge);
        var resultat = await service.ObtenirResumeJourneeAsync(horloge.AddDays(5));
        Assert.True(resultat.Succes);
        Assert.Equal(horloge.Date, resultat.Valeur!.Jour);
        Assert.Equal(horloge.Date, depot.DernierJour);
    }

    [Fact]
    public async Task CaisseService_JourneeUtiliseUneLecturePourLaListeEtLeResume()
    {
        var depot = new DepotPaiementsFaux
        {
            Paiements =
            [
                Paiement(1, 1500m, ModePaiement.Especes, new DateTime(2026, 11, 29)),
                Paiement(2, 2500m, ModePaiement.MobileMoney, new DateTime(2026, 11, 29)),
                Paiement(3, 1000m, ModePaiement.Carte, new DateTime(2026, 11, 29))
            ]
        };
        var service = new CaisseService(depot, new ParametresFaux(), () => true, () => new DateTime(2026, 11, 29));
        var resultat = await service.ObtenirJourneeAsync(new DateTime(2026, 11, 29));
        Assert.True(resultat.Succes);
        Assert.Equal(1, depot.NombreLecturesJour);
        Assert.Equal(resultat.Valeur!.Paiements.Sum(p => p.Montant), resultat.Valeur.Resume.Total);
        Assert.Equal(5000m, resultat.Valeur.Resume.Total);
    }

    [Fact]
    public async Task CaisseService_CalculeLesImpayesEtRetourneUnEchecPropre()
    {
        var aujourdhui = new DateTime(2026, 11, 29, 12, 0, 0);
        var depot = new DepotPaiementsFaux
        {
            Commandes =
            [
                Commande(1, 5000m, 1000m, StatutCommande.Pret, aujourdhui.AddDays(-1)),
                Commande(2, 2000m, 0m, StatutCommande.EnTraitement, aujourdhui.AddDays(1)),
                Commande(3, 900m, 0m, StatutCommande.Annule, aujourdhui.AddDays(-3)),
                Commande(4, 1000m, 1000m, StatutCommande.Pret, aujourdhui.AddDays(-4))
            ]
        };
        var service = new CaisseService(depot, new ParametresFaux(), () => true, () => aujourdhui);
        var resultat = await service.ObtenirImpayesAsync();
        Assert.True(resultat.Succes);
        Assert.Equal(2, resultat.Valeur!.NombreCommandes);
        Assert.Equal(1, resultat.Valeur.NombreEnRetard);
        Assert.Equal(6000m, resultat.Valeur.TotalImpaye);

        depot.ExceptionSimulee = new IOException("Base hors ligne");
        var erreur = await service.ObtenirJourneeAsync(aujourdhui);
        Assert.False(erreur.Succes);
        Assert.Contains("Une erreur est survenue", erreur.Message);
    }

    [Fact]
    public async Task CaisseService_ExporteLeFichierEtRetourneUneErreurDEcritureClaire()
    {
        var paiement = Paiement(1, 2500m, ModePaiement.Carte);
        paiement.DatePaiement = new DateTime(2026, 11, 29, 12, 30, 0);
        var depot = new DepotPaiementsFaux { Paiements = [paiement] };
        var service = new CaisseService(depot, new ParametresFaux(), () => true, () => new DateTime(2026, 11, 29));
        var chemin = Path.Combine(Path.GetTempPath(), $"caisse-{Guid.NewGuid():N}.csv");
        try
        {
            Assert.True((await service.ExporterCsvAsync(new DateTime(2026, 11, 29), chemin)).Succes);
            Assert.True(File.Exists(chemin));
            var dossierInexistant = Path.Combine(Path.GetTempPath(), $"absent-{Guid.NewGuid():N}", "caisse.csv");
            var erreur = await service.ExporterCsvAsync(new DateTime(2026, 11, 29), dossierInexistant);
            Assert.False(erreur.Succes);
            Assert.Contains("fermez-le s'il est ouvert", erreur.Message);
        }
        finally { if (File.Exists(chemin)) File.Delete(chemin); }
    }

    [Fact]
    public async Task CaisseService_EtVueModele_FiltrentEtExportentLesImpayes()
    {
        var aujourdhui = new DateTime(2026, 11, 29, 12, 0, 0);
        var p1 = Paiement(1, 1500m, ModePaiement.Especes, aujourdhui);
        p1.NumeroTicket = "PR-20261129-0001"; p1.ClientNom = "Amina"; p1.UtilisateurNom = "Danielle";
        var p2 = Paiement(2, 2500m, ModePaiement.MobileMoney, aujourdhui);
        p2.NumeroTicket = "PR-20261129-0002"; p2.ClientNom = "Paul"; p2.UtilisateurNom = "Danielle";

        var filtresMode = Laundrypress.App.ViewModels.CaisseViewModel.FiltrerPaiements([p1, p2], ModePaiement.MobileMoney, null);
        Assert.Single(filtresMode);
        Assert.Equal(2, filtresMode[0].Id);
        Assert.Single(Laundrypress.App.ViewModels.CaisseViewModel.FiltrerPaiements([p1, p2], null, "amina"));

        var c1 = Commande(1, 5000m, 1000m, StatutCommande.Pret, aujourdhui);
        c1.ClientNom = "Amina"; c1.ClientTelephone = "+237677000111";
        var c2 = Commande(2, 3000m, 0m, StatutCommande.Recu, aujourdhui.AddDays(1));
        c2.ClientNom = "Paul"; c2.ClientTelephone = "+237699222333";

        Assert.Single(Laundrypress.App.ViewModels.CaisseViewModel.FiltrerImpayes([c1, c2], "699222"));

        var csvImpayes = ExportCsvHelper.ConstruireImpayes([c1], "FCFA");
        Assert.Contains("Ticket;Client;Téléphone;Statut;Date prévue;Total;Déjà payé;Reste à payer", csvImpayes);
        Assert.Contains("PR-20261121-0001;Amina;+237677000111;Prêt;29/11/2026;5000;1000;4000", csvImpayes);

        var depot = new DepotPaiementsFaux { Commandes = [c1, c2] };
        var service = new CaisseService(depot, new ParametresFaux(), () => true, () => aujourdhui);
        var chemin = Path.Combine(Path.GetTempPath(), $"impayes-{Guid.NewGuid():N}.csv");
        try
        {
            var export = await service.ExporterImpayesCsvAsync(chemin);
            Assert.True(export.Succes);
            Assert.True(File.Exists(chemin));
        }
        finally { if (File.Exists(chemin)) File.Delete(chemin); }
    }

    private static PaiementDetail Paiement(int id, decimal montant, ModePaiement mode, DateTime? datePaiement = null) => new()
    {
        Id = id, CommandeId = id, Montant = montant, Mode = mode,
        DatePaiement = datePaiement ?? new DateTime(2026, 11, 28, 14, 30, 0), UtilisateurId = 1
    };

    private static CommandeListeItem Commande(int id, decimal total, decimal paye, StatutCommande statut, DateTime datePrevue) => new()
    {
        Id = id, NumeroTicket = $"PR-2026112{ id }-0001", MontantTotal = total, MontantPaye = paye,
        Statut = statut, DatePrevue = datePrevue
    };

    private sealed class DepotPaiementsFaux : IPaiementRepository
    {
        public List<PaiementDetail> Paiements { get; set; } = [];
        public List<CommandeListeItem> Commandes { get; set; } = [];
        public Exception? ExceptionSimulee { get; set; }
        public DateTime? DernierJour { get; private set; }
        public int NombreLecturesJour { get; private set; }
        public ResultatEnregistrementPaiement? Enregistrer(Paiement paiement, DbTransaction? transaction = null) => throw new NotImplementedException();
        public List<PaiementDetail> ObtenirParCommande(int commandeId) => throw new NotImplementedException();
        public PaiementDetail? ObtenirParId(int paiementId) => throw new NotImplementedException();
        public List<PaiementDetail> ObtenirParJour(DateTime jour)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;
            DernierJour = jour.Date; NombreLecturesJour++;
            return Paiements.Where(p => p.DatePaiement.Date == jour.Date).ToList();
        }
        public List<CommandeListeItem> ObtenirCommandesImpayees()
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;
            return Commandes;
        }
    }

    private sealed class ParametresFaux : IParametresService
    {
        public ParametresPressing Courants { get; } = new();
        public event EventHandler? ParametresChanges { add { } remove { } }
        public Task<ResultatOperation> RechargerAsync() => Task.FromResult(new ResultatOperation(true, string.Empty));
        public Task<ResultatOperation> EnregistrerAsync(ParametresPressing nouveaux) => Task.FromResult(new ResultatOperation(true, string.Empty));
    }
}
