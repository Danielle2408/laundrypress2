using System.Collections.ObjectModel;
using System.Windows.Media;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Models.Stats;
using Laundrypress.App.Services;
using Microsoft.Win32;

namespace Laundrypress.App.ViewModels;

public sealed record LigneStatistique(string Nom,string Detail,string Valeur,int Pourcentage,Brush Couleur)
{ public double Fraction=>Pourcentage/100d; }

public sealed class StatistiquesViewModel : ViewModelBase
{
    private readonly StatsService _service;private readonly Func<bool> _autorise;private readonly Func<DateTime> _horloge;private StatsPeriode? _stats;private bool _charge,_occupe,_parQuantite,_personnaliseeActive;private PresetPeriode _dernierPreset=PresetPeriode.SeptJours;private string _erreur="";private int _generation;
    public ObservableCollection<DonneeGraphique> Recettes {get;}=[];public ObservableCollection<LigneStatistique> Services {get;}=[];public ObservableCollection<LigneStatistique> Clients {get;}=[];public ObservableCollection<LigneStatistique> Statuts {get;}=[];
    public RelayCommand ActualiserCommand{get;}public RelayCommand ExporterCommand{get;}
    public StatistiquesViewModel(StatsService? service=null,Func<bool>? autorise=null,Func<DateTime>? horloge=null)
    {
        _service=service??App.Stats;_autorise=autorise??(()=>App.Auth.PeutAcceder(Ecrans.Statistiques));_horloge=horloge??(()=>DateTime.Now);
        ActualiserCommand=new RelayCommand(()=>_=ActualiserAsync());ExporterCommand=new RelayCommand(()=>_=ExporterAsync(),()=>_stats is not null&&_autorise()&&!EstOccupe);
        Debut=_horloge().Date.AddDays(-6);Fin=_horloge().Date;
    }
    public DateTime Debut{get;set;}public DateTime Fin{get;set;}
    public ResumePeriode? Resume=>_stats?.Resume;
    public string Devise=>App.Parametres.Courants.Devise;
    public string ImpayesResume=>Resume is null?"Impayés actuels : —":FormaterImpayesResume(Resume.ImpayesNombre,Resume.ImpayesMontant,Devise);
    public string TauxEncaissementTexte=>Resume is null?"—":FormaterTauxEncaissement(Resume.Encaisse,Resume.Facture);
    public bool EstCharge{get=>_charge;private set=>SetProperty(ref _charge,value);}
    public bool ParQuantite{get=>_parQuantite;set{if(SetProperty(ref _parQuantite,value)&&_stats is not null)RemplirServices(_stats);}}
    public bool EstOccupe{get=>_occupe;private set=>SetProperty(ref _occupe,value);}
    public string Erreur{get=>_erreur;private set=>SetProperty(ref _erreur,value);}
    public async Task ChargerAsync(PresetPeriode preset=PresetPeriode.SeptJours)
    {
        if(!_autorise()){NotificationService.Erreur("Accès refusé");return;}
        _personnaliseeActive=false;_dernierPreset=preset;
        var periode=PeriodesStats.DepuisPreset(preset,_horloge());await ChargerPeriodeAsync(periode);
    }
    public async Task AppliquerPersonnaliseeAsync()
    {
        var resultat=PeriodesStats.Personnalisee(Debut,Fin,_horloge());
        if(!resultat.Succes){Erreur=resultat.Message;return;}
        _personnaliseeActive=true;await ChargerPeriodeAsync(resultat.Periode!);
    }
    public Task ActualiserAsync()=>_personnaliseeActive?AppliquerPersonnaliseeAsync():ChargerAsync(_dernierPreset);
    private async Task ChargerPeriodeAsync(PeriodeStats periode)
    {
        var version=++_generation;Erreur="";var premiere=!EstCharge;EstOccupe=premiere;
        try
        {
            var resultat=await _service.ObtenirStatsPeriodeAsync(periode);if(version!=_generation)return;
            if(!resultat.Succes||resultat.Valeur is null){Erreur=resultat.Message;return;}
            _stats=resultat.Valeur;RemplirAffichages(_stats);OnPropertyChanged(nameof(Resume));OnPropertyChanged(nameof(Devise));OnPropertyChanged(nameof(ImpayesResume));OnPropertyChanged(nameof(TauxEncaissementTexte));EstCharge=true;ExporterCommand.RaiseCanExecuteChanged();
        }
        finally{if(version==_generation){EstOccupe=false;ExporterCommand.RaiseCanExecuteChanged();}}
    }
    private void RemplirAffichages(StatsPeriode s)
    {
        Recettes.Clear();foreach(var r in s.Recettes)Recettes.Add(new DonneeGraphique(r.Jour.ToString("dd/MM"),r.Montant,r.Jour.Date==_horloge().Date,$"{FormatDate.Court(r.Jour)} : {MonnaieHelper.Formater(r.Montant)} ({r.NombrePaiements} paiements)"));
        RemplirServices(s);
        Clients.Clear();var maxC=s.TopClients.Select(x=>x.TotalFacture).DefaultIfEmpty(0).Max();foreach(var x in s.TopClients)Clients.Add(new(x.Nom,$"{TelephoneHelper.Formater(x.Telephone)} · {x.NombreCommandes} commandes",MonnaieHelper.Formater(x.TotalFacture),Percent(x.TotalFacture,maxC),Brushes.SteelBlue));
        var repartis=s.RepartitionStatuts;var pourcentages=Pourcentages.Repartir(repartis.Select(x=>x.Nombre).ToArray());Statuts.Clear();for(var i=0;i<repartis.Count;i++)Statuts.Add(new(repartis[i].Statut.Libelle(),$"{repartis[i].Nombre} commandes",$"{pourcentages[i]} %",pourcentages[i],new BrushConverter().ConvertFromString(CouleursStatut.PourIndicateur(repartis[i].Statut)) as Brush??Brushes.Gray));
    }
    private void RemplirServices(StatsPeriode s)
    {
        Services.Clear();var lignes=_parQuantite?s.TopServices.OrderByDescending(x=>x.Quantite):s.TopServices.OrderByDescending(x=>x.ChiffreAffaires);
        var max=_parQuantite?s.TopServices.Select(x=>(decimal)x.Quantite).DefaultIfEmpty(0).Max():s.TopServices.Select(x=>x.ChiffreAffaires).DefaultIfEmpty(0).Max();
        foreach(var x in lignes){var valeur=_parQuantite?(decimal)x.Quantite:x.ChiffreAffaires;Services.Add(new(x.Nom,$"{x.Quantite} pièces",_parQuantite?x.Quantite.ToString():MonnaieHelper.Formater(x.ChiffreAffaires),Percent(valeur,max),Brushes.Teal));}
    }
    private static int Percent(decimal v,decimal max)=>max<=0?0:(int)Math.Round(v*100/max,MidpointRounding.AwayFromZero);
    public static string FormaterTauxEncaissement(decimal encaisse,decimal facture)=>facture<=0m?"—":$"{Math.Round(encaisse*100m/facture,0,MidpointRounding.AwayFromZero):0} %";
    public static string FormaterImpayesResume(int nombre,decimal montant,string devise)=>$"Impayés actuels : {nombre} {(nombre==1?"commande":"commandes")} · {MonnaieHelper.Formater(montant,devise)}";
    private async Task ExporterAsync()
    {
        if(_stats is null)return;var d=new SaveFileDialog{Filter="Fichier CSV (*.csv)|*.csv",FileName=$"recettes_{_stats.Periode.Debut:yyyy-MM-dd}_{_stats.Periode.FinExclue.AddDays(-1):yyyy-MM-dd}.csv"};if(d.ShowDialog()!=true)return;
        var r=await _service.ExporterRecettesCsvAsync(_stats,d.FileName);if(r.Succes)NotificationService.Succes(r.Message);else Erreur=r.Message;
    }
}
