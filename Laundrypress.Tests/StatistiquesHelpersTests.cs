using System.Globalization;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Models.Stats;

namespace Laundrypress.Tests;

public class StatistiquesHelpersTests
{
    [Fact]
    public void PeriodeSeptJoursInclutAujourdhuiEtLesSixPrecedents()
    {
        var p=PeriodesStats.DepuisPreset(PresetPeriode.SeptJours,new DateTime(2026,11,29,17,30,0));
        Assert.Equal(new DateTime(2026,11,23),p.Debut);Assert.Equal(new DateTime(2026,11,30),p.FinExclue);
    }
    [Fact]
    public void PeriodePersonnaliseeValideLesBornesEtLaDuree()
    {
        var today=new DateTime(2026,11,29);
        Assert.False(PeriodesStats.Personnalisee(today,today.AddDays(-1),today).Succes);
        Assert.False(PeriodesStats.Personnalisee(today.AddDays(-366),today,today).Succes);
        Assert.True(PeriodesStats.Personnalisee(today.AddDays(-365),today,today).Succes);
        var future=PeriodesStats.Personnalisee(today.AddDays(-1),today.AddDays(10),today).Periode!;
        Assert.Equal(today.AddDays(1),future.FinExclue);
    }
    [Fact]
    public void SerieRemplitLesJoursSansPaiementsEtPreserveLeTotal()
    {
        var p=new PeriodeStats(new DateTime(2026,1,1),new DateTime(2026,1,4));
        var series=SeriesJournalieres.RemplirJoursManquants(p,[new(new DateTime(2026,1,1),100,2),new(new DateTime(2026,1,3),50,1)]);
        Assert.Equal(3,series.Count);Assert.Equal(new decimal[]{100,0,50},series.Select(x=>x.Montant));Assert.Equal(150,series.Sum(x=>x.Montant));
    }
    [Fact]
    public void EchelleEtBarresRestentFinies()
    {
        var e=EchelleHelper.CalculerGraduations(4300);Assert.Equal(5000,e.Maximum);Assert.Equal(1000,e.Pas);Assert.True(e.Graduations.Count<=5);
        Assert.Equal(1000,EchelleHelper.CalculerGraduations(0).Maximum);
        var h=BarresLayout.CalculerHauteurs([10,-1,0],100,20);Assert.Equal(new[]{50d,0d,0d},h);Assert.All(BarresLayout.CalculerHauteurs([10],double.NaN,0),x=>Assert.True(double.IsFinite(x)));
    }
    [Theory]
    [InlineData(850,"850")][InlineData(1500,"1,5 k")][InlineData(2000,"2 k")][InlineData(1200000,"1,2 M")]
    public void FormatCompactEstInvariant(decimal valeur,string attendu)
    {
        var ancien=CultureInfo.CurrentCulture;try{CultureInfo.CurrentCulture=new CultureInfo("en-US");Assert.Equal(attendu,MonnaieHelper.FormatCompact(valeur));CultureInfo.CurrentCulture=new CultureInfo("fr-FR");Assert.Equal(attendu,MonnaieHelper.FormatCompact(valeur));}finally{CultureInfo.CurrentCulture=ancien;}
    }
    [Fact]
    public void PourcentagesArronditParPlusFortResteEtGereLesZeros()
    {
        Assert.Equal(new[]{34,33,33},Pourcentages.Repartir([1,1,1]));Assert.Equal(new[]{0,0,0},Pourcentages.Repartir([0,0,0]));Assert.Equal(100,Pourcentages.Repartir([5,3]).Sum());
    }

    [Fact]
    public async Task StatistiquesViewModel_ConserveLaPeriodeLorsDeActualisationEtCalculeLeTaux()
    {
        Assert.Equal("—",Laundrypress.App.ViewModels.StatistiquesViewModel.FormaterTauxEncaissement(0m,0m));
        Assert.Equal("75 %",Laundrypress.App.ViewModels.StatistiquesViewModel.FormaterTauxEncaissement(3000m,4000m));
        Assert.Equal("Impayés actuels : 1 commande · 500\u00A0FCFA",Laundrypress.App.ViewModels.StatistiquesViewModel.FormaterImpayesResume(1,500m,"FCFA"));

        var depot=new FauxStatsDepot();
        var service=new Laundrypress.App.Services.StatsService(depot,()=>true,new FauxContexte(),()=>true);
        var vm=new Laundrypress.App.ViewModels.StatistiquesViewModel(service,()=>true,()=>new DateTime(2026,11,29));
        await vm.ChargerAsync(PresetPeriode.TrenteJours);
        await vm.ActualiserAsync();
        Assert.Equal(new DateTime(2026,10,31),depot.DernierePeriode!.Debut);
        Assert.Equal(new DateTime(2026,11,30),depot.DernierePeriode.FinExclue);
        Assert.Equal("50 %",Laundrypress.App.ViewModels.StatistiquesViewModel.FormaterTauxEncaissement(vm.Resume!.Encaisse,vm.Resume.Facture));
    }

    private sealed class FauxContexte : Laundrypress.App.Services.IContexteUtilisateur
    {
        public Utilisateur? UtilisateurCourant { get; } = new() { Id = 1, Role = RoleUtilisateur.Admin };
    }

    private sealed class FauxStatsDepot : Laundrypress.App.Data.IStatsRepository
    {
        public PeriodeStats? DernierePeriode { get; private set; }
        public Laundrypress.App.Models.Stats.ResumeDuJourStats ObtenirResumeDuJour(DateTime jour,bool inclureMontants)=>new(jour,0,0,0,0,0,0,0);
        public IReadOnlyList<Laundrypress.App.Models.Stats.RecetteJour> ObtenirRecettesParJour(PeriodeStats p){DernierePeriode=p;return [];}
        public Laundrypress.App.Models.Stats.ResumePeriode ObtenirResumePeriode(PeriodeStats p){DernierePeriode=p;return new(500m,1000m,2,500m,100m,1);}
        public IReadOnlyList<Laundrypress.App.Models.Stats.TopService> ObtenirTopServices(PeriodeStats p,int limite=5)=>[];
        public IReadOnlyList<Laundrypress.App.Models.Stats.TopClient> ObtenirTopClients(PeriodeStats p,int limite=5)=>[];
        public IReadOnlyList<Laundrypress.App.Models.Stats.RepartitionStatut> ObtenirRepartitionStatuts(PeriodeStats p)=>[];
    }
}
