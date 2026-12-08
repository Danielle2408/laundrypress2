using System.Collections.ObjectModel;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Services;
using System.Windows.Threading;
using System.ComponentModel;
using System.Windows.Data;

namespace Laundrypress.App.ViewModels;

public sealed class RappelsViewModel : ViewModelBase
{
    private bool _chargement; private string _message = string.Empty; private CandidatRappel? _selection;
    private readonly DispatcherTimer _minuteur=new(DispatcherPriority.Background){Interval=TimeSpan.FromSeconds(30)};
    private List<CandidatRappel> _parcours=[]; private int _indexParcours=-1; private string _progression=string.Empty;
    public ObservableCollection<CandidatRappel> Candidats { get; } = [];
    public ICollectionView CandidatsGroupes { get; }
    public CandidatRappel? Selection { get => _selection; set { if(SetProperty(ref _selection,value)){OnPropertyChanged(nameof(ApercuMessage));EnvoyerCommand.RaiseCanExecuteChanged();} } }
    public string Message { get=>_message; private set=>SetProperty(ref _message,value); }
    public bool Chargement { get=>_chargement; private set=>SetProperty(ref _chargement,value); }
    public string Regles => $"Premier rappel après {App.Parametres.Courants.RappelApresJours} jours. Intervalle de {App.Parametres.Courants.RappelIntervalleJours} jours, maximum {App.Parametres.Courants.RappelMax} rappels.";
    public int NombreEligibles=>Candidats.Count(x=>x.Eligible); public int NombreRappeles=>Candidats.Count(x=>x.NombreRappels>0); public int NombreSansConsentement=>Candidats.Count(x=>!x.AccepteWhatsApp);
    public string Progression { get=>_progression; private set=>SetProperty(ref _progression,value); }
    public bool ParcoursLienActif=>_indexParcours>=0&&_indexParcours<_parcours.Count;
    public string TexteParcours=>ParcoursLienActif?$"Rappel {_indexParcours+1} sur {_parcours.Count} — {_parcours[_indexParcours].Ticket}":string.Empty;
    public string ApercuMessage => Selection is null ? string.Empty : GabaritMessage.Remplir(App.Parametres.Courants.ModeleMessageRappel,new ValeursMessage(Selection.NomClient,Selection.Ticket,string.Empty,Math.Max(0,(DateTime.Today-Selection.DatePret.Date).Days).ToString(),App.Parametres.Courants.NomPressing,App.Parametres.Courants.Adresse,App.Parametres.Courants.Telephone));
    public RelayCommand ActualiserCommand { get; }
    public RelayCommand EnvoyerCommand { get; }
    public RelayCommand EnvoyerSelectionnesCommand { get; }
    public RelayCommand OuvrirRappelCommand { get; }
    public RelayCommand SuivantCommand { get; }
    public RappelsViewModel()
    {
        CandidatsGroupes=CollectionViewSource.GetDefaultView(Candidats);
        CandidatsGroupes.GroupDescriptions.Add(new PropertyGroupDescription(nameof(CandidatRappel.GroupeClient)));
        ActualiserCommand=new RelayCommand(async()=>await ActualiserAsync());
        EnvoyerCommand=new RelayCommand(async()=>await EnvoyerAsync(),()=>Selection is not null);
        EnvoyerSelectionnesCommand=new RelayCommand(async()=>await EnvoyerSelectionnesAsync(),()=>Candidats.Any(x=>x.Selectionne));
        OuvrirRappelCommand=new RelayCommand(async()=>await OuvrirRappelCourantAsync(),()=>ParcoursLienActif);
        SuivantCommand=new RelayCommand(PasserAuSuivant,()=>ParcoursLienActif);
        _minuteur.Tick+=async(_,_)=>await ActualiserAsync();
        _=ActualiserAsync();
    }
    public async Task ActualiserAsync()
    {
        Chargement=true; Message=string.Empty;
        try
        {
            var result=await Task.Run(()=>App.NotificationsClients.ObtenirRappelsAEnvoyer());
            Candidats.Clear(); foreach(var c in result){var e=RegleRappel.Evaluer(StatutCommande.Pret,c.DatePret,DateTime.Now,c.NombreRappels,c.DernierRappel,App.Parametres.Courants,c.AccepteWhatsApp,TelephoneHelper.Normaliser(c.Telephone).Valide);c.Eligible=e.Eligible;c.EnRetard=c.JoursDepuisPret>=App.Parametres.Courants.RappelApresJours;c.Raison=e.Raison;c.PropertyChanged+=(_,args)=>{if(args.PropertyName==nameof(CandidatRappel.Selectionne))EnvoyerSelectionnesCommand.RaiseCanExecuteChanged();};Candidats.Add(c);}
            if(Candidats.Count==0) Message="Aucun rappel à envoyer.";
            OnPropertyChanged(nameof(NombreEligibles));OnPropertyChanged(nameof(NombreRappeles));OnPropertyChanged(nameof(NombreSansConsentement));EnvoyerSelectionnesCommand.RaiseCanExecuteChanged();
        }
        catch(Exception ex) { Journal.Erreur("Impossible de charger les rappels",ex); Message=ErreurBaseHelper.Message(ex); }
        finally { Chargement=false; }
    }
    public void Activer(){_minuteur.Start();_=ActualiserAsync();}
    public void Desactiver()=>_minuteur.Stop();
    private async Task EnvoyerAsync()
    {
        if(Selection is null)return;
        var r=await App.NotificationsClients.EnvoyerRappelAsync(Selection.CommandeId);
        Message=r.Message; await ActualiserAsync();
    }
    private async Task EnvoyerSelectionnesAsync()
    {
        _parcours=Candidats.Where(x=>x.Selectionne).ToList();if(_parcours.Count==0)return;
        if(App.Config.ObtenirWhatsApp().Mode==ModeWhatsApp.Lien){_indexParcours=0;OnPropertyChanged(nameof(ParcoursLienActif));OnPropertyChanged(nameof(TexteParcours));OuvrirRappelCommand.RaiseCanExecuteChanged();SuivantCommand.RaiseCanExecuteChanged();return;}
        var result=await App.NotificationsClients.EnvoyerRappelsAsync(_parcours.Select(x=>x.CommandeId),p=>Progression=$"Traitement {p.Traites}/{p.Total} — {p.CommandeId}");
        Progression=$"Envoyés : {result.Envoyes} · Préparés : {result.Prepares} · Ignorés : {result.Ignores} · Échecs : {result.Echecs} · Refusés : {result.Refuses}";
        await ActualiserAsync();
    }
    private async Task OuvrirRappelCourantAsync()
    {
        if(!ParcoursLienActif)return;var c=_parcours[_indexParcours];Progression=$"Préparation de {_indexParcours+1}/{_parcours.Count} — {c.Ticket}";
        var r=await App.NotificationsClients.EnvoyerRappelAsync(c.CommandeId);Progression=r.Message;await ActualiserAsync();
    }
    private void PasserAuSuivant()
    {
        _indexParcours++;if(_indexParcours>=_parcours.Count){_indexParcours=-1;Progression="Parcours terminé.";}
        OnPropertyChanged(nameof(ParcoursLienActif));OnPropertyChanged(nameof(TexteParcours));OuvrirRappelCommand.RaiseCanExecuteChanged();SuivantCommand.RaiseCanExecuteChanged();
    }
}
