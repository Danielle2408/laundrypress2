using Laundrypress.App.Data;
using Laundrypress.App.Models;
using Laundrypress.App.Models.Stats;
using Laundrypress.App.Services;

namespace Laundrypress.Tests;

public class StatsServiceTests
{
    private sealed class Depot : IStatsRepository
    {
        public bool Echouer {get;set;} public DateTime JourLu{get;private set;} public bool InclureMontants{get;private set;}
        private void Verifier(){if(Echouer)throw new IOException("Indisponible");}
        public ResumeDuJourStats ObtenirResumeDuJour(DateTime jour,bool inclureMontants){Verifier();JourLu=jour;InclureMontants=inclureMontants;return new(jour,1,2,inclureMontants?42:null,3,4,inclureMontants?25:null,5);}
        public IReadOnlyList<RecetteJour> ObtenirRecettesParJour(PeriodeStats p){Verifier();return [new(p.Debut,100,2)];}
        public ResumePeriode ObtenirResumePeriode(PeriodeStats p){Verifier();return new(100,300,2,0,0,0);}
        public IReadOnlyList<TopService> ObtenirTopServices(PeriodeStats p,int limite=5){Verifier();return Enumerable.Range(0,8).Select(i=>new TopService(i,"S"+i,10-i,(8-i)*100)).Take(limite).ToArray();}
        public IReadOnlyList<TopClient> ObtenirTopClients(PeriodeStats p,int limite=5){Verifier();return Enumerable.Range(0,8).Select(i=>new TopClient(i,"C"+i,"+237677123456",8-i,(8-i)*100)).Take(limite).ToArray();}
        public IReadOnlyList<RepartitionStatut> ObtenirRepartitionStatuts(PeriodeStats p){Verifier();return [new(StatutCommande.Pret,2),new(StatutCommande.Retire,1)];}
    }
    private sealed class Contexte(Utilisateur? utilisateur):IContexteUtilisateur { public Utilisateur? UtilisateurCourant{get;}=utilisateur; }
    private static StatsService Creer(Depot depot,bool peutVoir=true,bool connecte=true,bool admin=true,RoleUtilisateur? role=null)=>new(depot,()=>admin,new Contexte(connecte?new Utilisateur{Id=1,Role=role??(admin?RoleUtilisateur.Admin:RoleUtilisateur.Operateur)}:null),()=>peutVoir);
    [Fact]
    public async Task StatsRefuseSansAccesEtRemplitLesSeriesEtStatuts()
    {
        var depot=new Depot();var p=new PeriodeStats(new DateTime(2026,1,1),new DateTime(2026,1,4));
        Assert.Equal("Accès refusé",(await Creer(depot,admin:false).ObtenirStatsPeriodeAsync(p)).Message);
        var r=await Creer(depot).ObtenirStatsPeriodeAsync(p);Assert.True(r.Succes);var s=r.Valeur!;
        Assert.Equal(3,s.Recettes.Count);Assert.Equal(100,s.Recettes.Sum(x=>x.Montant));Assert.Equal(150,s.Resume.PanierMoyen);Assert.Equal(5,s.RepartitionStatuts.Count);Assert.Equal(5,s.TopServices.Count);Assert.Equal(5,s.TopClients.Count);
    }
    [Fact]
    public async Task ResumeDuJourNeDemandePasAutorisationEtExceptionEstPropre()
    {
        var depot=new Depot();var service=Creer(depot,peutVoir:false,admin:false);var d=new DateTime(2026,11,29,12,20,0);
        var lecture=await service.ObtenirResumeDuJourAsync(d);Assert.True(lecture.Succes);Assert.Equal(d.Date,depot.JourLu);Assert.False(depot.InclureMontants);Assert.Null(lecture.Valeur!.Recette);Assert.Null(lecture.Valeur.ImpayesMontant);Assert.Equal(1,lecture.Valeur.Depots);Assert.Equal(5,lecture.Valeur.ImpayesNombre);
        var adminDepot=new Depot();var resumeAdmin=await Creer(adminDepot,peutVoir:true,admin:true).ObtenirResumeDuJourAsync(d);Assert.True(adminDepot.InclureMontants);Assert.Equal(42,resumeAdmin.Valeur!.Recette);
        var caisseDepot=new Depot();var resumeCaissier=await Creer(caisseDepot,peutVoir:true,admin:false,role:RoleUtilisateur.Caissier).ObtenirResumeDuJourAsync(d);Assert.True(caisseDepot.InclureMontants);Assert.Equal(25,resumeCaissier.Valeur!.ImpayesMontant);
        Assert.False((await Creer(new Depot(),connecte:false).ObtenirResumeDuJourAsync(d)).Succes);
        depot.Echouer=true;Assert.False((await service.ObtenirResumeDuJourAsync(d)).Succes);Assert.False((await Creer(depot).ObtenirStatsPeriodeAsync(new(d.Date,d.Date.AddDays(1)))).Succes);
    }
    [Fact]
    public async Task ExportRecettesCsvEcritBOMEtUneLigneParJour()
    {
        var service=Creer(new Depot());var p=new PeriodeStats(new DateTime(2026,1,1),new DateTime(2026,1,3));
        var stats=new StatsPeriode(p,new ResumePeriode(1,1,1,1,0,0),[new(p.Debut,1250,2),new(p.Debut.AddDays(1),0,0)],[],[],[]);
        var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".csv");try{var r=await service.ExporterRecettesCsvAsync(stats,path);Assert.True(r.Succes);var bytes=await File.ReadAllBytesAsync(path);Assert.True(bytes.Take(3).SequenceEqual(new byte[]{0xEF,0xBB,0xBF}));var csv=await File.ReadAllTextAsync(path);Assert.Contains("Date;Recette;Paiements",csv);Assert.Contains("01/01/2026;1250;2",csv);Assert.Equal(3,csv.Split("\r\n").Length);}finally{if(File.Exists(path))File.Delete(path);}
        var impossible=await service.ExporterRecettesCsvAsync(stats,Path.Combine(path,"child.csv"));Assert.False(impossible.Succes);
    }
}
