using System.Collections.ObjectModel;
using System.Windows.Threading;
using System.Windows;
using System.Windows.Media;
using Laundrypress.App.Controls;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Models.Stats;
using Laundrypress.App.Services;

namespace Laundrypress.App.ViewModels;

public sealed class CarteDashboardItem(string cle,string titre,string icone,ModeCompteur mode,Action action):ViewModelBase
{
    private decimal _valeur;private bool _alerte;
    public string Cle{get;}=cle;public string Titre{get;}=titre;public Geometry? Icone{get;}=Application.Current?.TryFindResource(icone) as Geometry;public ModeCompteur Mode{get;}=mode;public RelayCommand Commande{get;}=new(action);
    public decimal Valeur{get=>_valeur;set{if(SetProperty(ref _valeur,value))OnPropertyChanged(nameof(LibelleRetards));}}
    public event EventHandler<bool>? AlerteChangee;
    public bool Alerte{get=>_alerte;set{if(SetProperty(ref _alerte,value))AlerteChangee?.Invoke(this,value);}}
    public string LibelleRetards=>Laundrypress.App.Helpers.EtatRetards.Evaluer((int)Valeur).Libelle;
}

public sealed class CommandePrioritaireItem:ViewModelBase
{
    private CommandeListeItem _commande;private DateTime _maintenant;
    public CommandePrioritaireItem(CommandeListeItem commande,DateTime maintenant)
    {
        _commande=commande;_maintenant=maintenant;
    }
    public CommandeListeItem Commande=>_commande;public string Age=>AgeCommande.Libelle(_commande.DateDepot,_maintenant);public string DateDepot=>FormatDate.JourComplet(_commande.DateDepot);public string DatePrevue=>FormatDate.JourComplet(_commande.DatePrevue);
    public bool EnRetard=>_commande.EstEnRetard;public bool Urgent=>_commande.Urgent;
    public RelayCommand OuvrirCommand=>new(()=>NavigationService.Naviguer(Ecrans.Commandes,Commande.NumeroTicket));
    public void Actualiser(CommandeListeItem commande,DateTime maintenant)
    {
        _commande=commande;_maintenant=maintenant;
        OnPropertyChanged(nameof(Commande));OnPropertyChanged(nameof(Age));OnPropertyChanged(nameof(DateDepot));OnPropertyChanged(nameof(DatePrevue));OnPropertyChanged(nameof(EnRetard));OnPropertyChanged(nameof(Urgent));
    }
}

/// <summary>Présente une lecture cohérente des compteurs et des priorités du jour.</summary>
public sealed class DashboardViewModel:ViewModelBase,IDisposable
{
    private readonly DispatcherTimer _minuteur;
    private readonly Func<DateTime> _horloge;
    private bool _estOccupe,_premierChargement=true,_echec,_actualisationEnCours;
    private string _salutation="Bonjour",_dateDuJour=string.Empty,_nomUtilisateur=string.Empty;
    private int _prets,_impayesNombre;
    private decimal? _impayesMontant;
    private int? _incidentsOuverts;
    private int _rappelsAEnvoyer;
    public ObservableCollection<CarteDashboardItem> Cartes{get;}=[];
    public ObservableCollection<CommandePrioritaireItem> CommandesPrioritaires{get;}=[];
    public RelayCommand NouveauDepotCommand{get;}public RelayCommand OuvrirRetraitCommand{get;}public RelayCommand OuvrirPretsCommand{get;}public RelayCommand OuvrirIncidentsCommand{get;}public RelayCommand RetenterCommand{get;}
    public RelayCommand OuvrirRappelsCommand { get; }
    public RelayCommand OuvrirCaisseCommand { get; }
    public DashboardViewModel():this(()=>DateTime.Now,new DispatcherTimer(DispatcherPriority.Background)){}
    public DashboardViewModel(Func<DateTime> horloge,DispatcherTimer minuteur)
    {
        _horloge=horloge;_minuteur=minuteur;_minuteur.Interval=TimeSpan.FromSeconds(30);_minuteur.Tick+=Minuteur_Tick;
        NouveauDepotCommand=new RelayCommand(()=>NavigationService.Naviguer(Ecrans.Depot),()=>PeutNouveauDepot);
        OuvrirRetraitCommand=new RelayCommand(()=>NavigationService.Naviguer(Ecrans.Retrait),()=>PeutRetrait);
        OuvrirPretsCommand=new RelayCommand(()=>NavigationService.Naviguer(Ecrans.Commandes,new ParametreCommandesFiltre(false,StatutCommande.Pret)));
        OuvrirIncidentsCommand=new RelayCommand(()=>NavigationService.Naviguer(Ecrans.Incidents),()=>PeutVoirIncidents);
        OuvrirRappelsCommand=new RelayCommand(()=>NavigationService.Naviguer(Ecrans.Rappels),()=>PeutVoirRappels);
        OuvrirCaisseCommand=new RelayCommand(()=>NavigationService.Naviguer(Ecrans.Caisse),()=>PeutVoirRecette);
        RetenterCommand=new RelayCommand(async()=>await ActualiserAsync());
        ActualiserIdentite();ConstruireCartes();
    }
    public bool PeutNouveauDepot=>App.Auth.PeutAcceder(Ecrans.Depot);public bool PeutRetrait=>App.Auth.PeutAcceder(Ecrans.Retrait);
    public bool PeutVoirIncidents=>App.Auth.PeutAcceder(Ecrans.Incidents);public bool PeutVoirRecette=>App.Auth.PeutVoirRecette();
    public bool PeutVoirRappels=>App.Auth.PeutAcceder(Ecrans.Rappels);
    public string Salutation{get=>_salutation;private set=>SetProperty(ref _salutation,value);}
    public string DateDuJour{get=>_dateDuJour;private set=>SetProperty(ref _dateDuJour,value);}
    public string NomUtilisateur{get=>_nomUtilisateur;private set=>SetProperty(ref _nomUtilisateur,value);}
    public int Prets{get=>_prets;private set=>SetProperty(ref _prets,value);}
    public int ImpayesNombre{get=>_impayesNombre;private set=>SetProperty(ref _impayesNombre,value);}
    public decimal? ImpayesMontant{get=>_impayesMontant;private set=>SetProperty(ref _impayesMontant,value);}
    public int? IncidentsOuverts{get=>_incidentsOuverts;private set=>SetProperty(ref _incidentsOuverts,value);}
    public int RappelsAEnvoyer { get=>_rappelsAEnvoyer; private set=>SetProperty(ref _rappelsAEnvoyer,value); }
    public bool EstOccupe{get=>_estOccupe;private set=>SetProperty(ref _estOccupe,value);}
    public bool Echec{get=>_echec;private set=>SetProperty(ref _echec,value);}
    public string MessageErreur=>"Les données du tableau de bord ne sont pas disponibles. Vérifiez la connexion à la base.";
    public bool AucuneCommandeEnCours=>CommandesPrioritaires.Count==0;
    public string Devise => App.Parametres.Courants.Devise;
    public int NombreCartes=>Math.Max(1,Cartes.Count);
    public string ImpayesResume=>FormaterImpayesResume(ImpayesNombre,ImpayesMontant,Devise);
    public static string FormaterImpayesResume(int nombre,decimal? montant,string devise)
    {
        var libelle=nombre==1?"commande":"commandes";
        return montant is { } valeur?$"Impayés : {nombre} {libelle} · {MonnaieHelper.Formater(valeur,devise)}":$"Impayés : {nombre} {libelle}";
    }
    public void Activer(){_minuteur.Start();ActualiserIdentite();_=ActualiserAsync();}
    public void Desactiver()=>_minuteur.Stop();
    public void Dispose(){Desactiver();_minuteur.Tick-=Minuteur_Tick;}
    private async void Minuteur_Tick(object? sender,EventArgs e)=>await ActualiserAsync();
    public async Task ActualiserAsync()
    {
        if(_actualisationEnCours)return;
        _actualisationEnCours=true;
        if(_premierChargement)EstOccupe=true;
        var aujourdhui=_horloge().Date;var statsTask=App.Stats.ObtenirResumeDuJourAsync(aujourdhui);var commandesTask=App.Commandes.ObtenirEnCoursLesPlusAnciennesAsync(5);
        var incidentsTask=PeutVoirIncidents?App.Incidents.CompterAsync():Task.FromResult(new ResultatOperation<(int Ouverts,int Resolus,int Abandonnees)>(true,"",default));
        try
        {
            ActualiserIdentite();
            await Task.WhenAll(statsTask,commandesTask,incidentsTask);
            var stats=await statsTask;var commandes=await commandesTask;var incidents=await incidentsTask;
            if(!stats.Succes||!commandes.Succes||!incidents.Succes){Echec=true;return;}
            Echec=false;var s=stats.Valeur!;MettreAJourCartes(s);Prets=s.PretsNonRetires;ImpayesNombre=s.ImpayesNombre;ImpayesMontant=s.ImpayesMontant;
            IncidentsOuverts=PeutVoirIncidents?incidents.Valeur.Ouverts:null;
            if(PeutVoirRappels) RappelsAEnvoyer=await Task.Run(()=>App.NotificationsClients.ObtenirRappelsAEnvoyer().Count(x=>RegleRappel.Evaluer(StatutCommande.Pret,x.DatePret,_horloge(),x.NombreRappels,x.DernierRappel,App.Parametres.Courants,x.AccepteWhatsApp,TelephoneHelper.Normaliser(x.Telephone).Valide).Eligible));
            var liste=commandes.Valeur??[];
            var maintenant=_horloge();
            if(!CommandesPrioritaires.Select(x=>x.Commande.Id).SequenceEqual(liste.Select(x=>x.Id)))
            {CommandesPrioritaires.Clear();foreach(var c in liste)CommandesPrioritaires.Add(new(c,maintenant));}
            else for(var i=0;i<liste.Count;i++)CommandesPrioritaires[i].Actualiser(liste[i],maintenant);
            OnPropertyChanged(nameof(AucuneCommandeEnCours));
            ActualiserIdentite();
            OnPropertyChanged(nameof(PeutNouveauDepot));OnPropertyChanged(nameof(PeutRetrait));OnPropertyChanged(nameof(PeutVoirIncidents));OnPropertyChanged(nameof(PeutVoirRecette));OnPropertyChanged(nameof(PeutVoirRappels));
            OnPropertyChanged(nameof(Devise));OnPropertyChanged(nameof(ImpayesResume));OuvrirCaisseCommand.RaiseCanExecuteChanged();
        }
        catch(Exception ex){Journal.Erreur("Actualisation du tableau de bord impossible",ex);Echec=true;}
        finally{if(_premierChargement){_premierChargement=false;EstOccupe=false;}_actualisationEnCours=false;}
    }
    private void ActualiserIdentite()
    {
        var maintenant=_horloge();Salutation=Laundrypress.App.Helpers.Salutation.Pour(maintenant);DateDuJour=FormatDate.JourComplet(maintenant);NomUtilisateur=Laundrypress.App.Helpers.Salutation.PremierPrenom(Session.UtilisateurCourant?.Nom);
    }
    private void ConstruireCartes()
    {
        var cles=CartesDashboard.CartesVisibles(PeutVoirRecette);
        if(Cartes.Select(x=>x.Cle).SequenceEqual(cles))return;
        Cartes.Clear();
        foreach(var cle in cles)
        {
            var item=cle switch
            {
                "Depots"=>new CarteDashboardItem(cle,"Dépôts du jour","IconeDepot",ModeCompteur.Entier,()=>NavigationService.Naviguer(Ecrans.Commandes)),
                "Retraits"=>new CarteDashboardItem(cle,"Retraits du jour","IconeRetrait",ModeCompteur.Entier,()=>NavigationService.Naviguer(Ecrans.Commandes,new ParametreCommandesFiltre(false,StatutCommande.Retire))),
                "Recette"=>new CarteDashboardItem(cle,"Recette du jour","IconeCaisse",ModeCompteur.Monnaie,()=>NavigationService.Naviguer(Ecrans.Caisse)),
                _=>new CarteDashboardItem("Retards","Commandes en retard","IconeIncidents",ModeCompteur.Entier,()=>NavigationService.Naviguer(Ecrans.Commandes,new ParametreCommandesFiltre(true,null)))
            };
            Cartes.Add(item);
        }
        OnPropertyChanged(nameof(NombreCartes));
    }
    private void MettreAJourCartes(ResumeDuJourStats stats)
    {
        ConstruireCartes();
        foreach(var c in Cartes)
        {
            c.Valeur=c.Cle switch{"Depots"=>stats.Depots,"Retraits"=>stats.Retraits,"Recette"=>stats.Recette??0,"Retards"=>stats.Retards,_=>0};
            if(c.Cle=="Retards")c.Alerte=stats.Retards>0;
        }
        OnPropertyChanged(nameof(ImpayesMontant));
    }
}
