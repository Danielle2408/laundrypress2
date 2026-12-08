using System.Collections.ObjectModel;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Services;

namespace Laundrypress.App.ViewModels;

/// <summary>État de l'écran de déclaration, résolution et suivi des abandons.</summary>
public sealed class IncidentsViewModel : ViewModelBase
{
    private bool _estAutorise;
    private bool _chargementInitial;
    private bool _erreurChargement;
    private bool _envoiEnCours;
    private bool _rechercheCommandeEnCours;
    private string _recherche = string.Empty;
    private string _ticketSaisie = string.Empty;
    private string _description = string.Empty;
    private string _resolution = string.Empty;
    private string _erreurTicket = string.Empty;
    private string _erreurDeclaration = string.Empty;
    private string _erreurResolution = string.Empty;
    private CommandeListeItem? _commandeConfirmee;
    private TypeIncident? _typeChoisi;
    private IncidentDetail? _selection;
    private string? _modeTiroir;
    private int _onglet;
    private int _ouverts;
    private int _resolus;
    private int _abandonnees;
    private int _joursAbandon;
    private long _versionRecherche;
    private long _versionTicket;
    private long _versionChargement;
    private bool _premierChargementTermine;
    private string? _ticketInitial;
    private int? _incidentMisEnEvidence;
    private FiltreIncident _filtre = FiltreIncident.Tous;

    public IncidentsViewModel()
    {
        EstAutorise = App.Auth.PeutAcceder(Ecrans.Incidents);
        _ticketInitial = ParametreNavigation.Consommer<ParametreIncidentTicket>()?.NumeroTicket;
        JoursAbandon = App.Parametres.Courants.JoursAbandon;
        App.Parametres.ParametresChanges += ParametresChanges;
        ActualiserCommand = new RelayCommand(async () => await ActualiserAsync());
        OuvrirDeclarationCommand = new RelayCommand(OuvrirDeclaration);
        FermerTiroirCommand = new RelayCommand(FermerTiroir);
        RechercherTicketCommand = new RelayCommand(async () => await RechercherCommandeAsync());
        ChoisirTypeCommand = new RelayCommand(p => { if (Enum.TryParse<TypeIncident>(p?.ToString(), out var type)) { TypeChoisi = type; ErreurDeclaration = string.Empty; } });
        DeclarerCommand = new RelayCommand(async () => await DeclarerAsync(), PeutDeclarer);
        ResoudreCommand = new RelayCommand(async () => await ResoudreAsync(), () => !EnvoiEnCours && Selection is { Resolu: false } && PeutResoudre);
        VoirCommandeCommand = new RelayCommand(VoirCommande, () => Selection is not null);
        ReinitialiserFiltresCommand = new RelayCommand(() => { Recherche = string.Empty; Filtre = FiltreIncident.Tous; });
        ChoisirFiltreCommand = new RelayCommand(p => { if (Enum.TryParse<FiltreIncident>(p?.ToString(), out var filtre)) Filtre = filtre; });
        OuvrirDepuisAbandonCommand = new RelayCommand(p =>
        {
            if (p is CommandeAbandonnee commande) { TicketSaisie = commande.NumeroTicket; CommandeConfirmee = commande; OuvrirDeclaration(); }
        });
        AllerCommandeAbandonCommand = new RelayCommand(p =>
        {
            if (p is CommandeAbandonnee commande) NavigationService.Naviguer(Ecrans.Commandes, commande.NumeroTicket);
        });
        EnvoyerRappelAbandonCommand = new RelayCommand(async p =>
        {
            if (p is not CommandeAbandonnee commande || !PeutResoudre) return;
            EnvoiEnCours=true;
            try { var r=await App.NotificationsClients.EnvoyerRappelAsync(commande.Id); if(r.Succes) NotificationService.Succes(r.Message); else NotificationService.Erreur(r.Message); await ActualiserAsync(); }
            catch(Exception ex){Journal.Erreur("Envoi de rappel depuis les incidents impossible",ex);NotificationService.Erreur(ErreurBaseHelper.Message(ex));}
            finally{EnvoiEnCours=false;}
        },p=>p is CommandeAbandonnee && PeutResoudre && !EnvoiEnCours);
        _ = ChargerAsync();
    }

    public enum FiltreIncident { Ouverts, Resolus, Tous }
    public ObservableCollection<IncidentDetail> Incidents { get; } = [];
    public ObservableCollection<CommandeAbandonnee> CommandesAbandonnees { get; } = [];
    public RelayCommand ActualiserCommand { get; }
    public RelayCommand OuvrirDeclarationCommand { get; }
    public RelayCommand FermerTiroirCommand { get; }
    public RelayCommand RechercherTicketCommand { get; }
    public RelayCommand ChoisirTypeCommand { get; }
    public RelayCommand DeclarerCommand { get; }
    public RelayCommand ResoudreCommand { get; }
    public RelayCommand VoirCommandeCommand { get; }
    public RelayCommand ReinitialiserFiltresCommand { get; }
    public RelayCommand ChoisirFiltreCommand { get; }
    public RelayCommand OuvrirDepuisAbandonCommand { get; }
    public RelayCommand AllerCommandeAbandonCommand { get; }
    public RelayCommand EnvoyerRappelAbandonCommand { get; }

    public bool EstAutorise { get => _estAutorise; private set => SetProperty(ref _estAutorise, value); }
    public bool ChargementInitial { get => _chargementInitial; private set => SetProperty(ref _chargementInitial, value); }
    public bool ErreurChargement { get => _erreurChargement; private set => SetProperty(ref _erreurChargement, value); }
    public bool EnvoiEnCours { get => _envoiEnCours; private set { if (SetProperty(ref _envoiEnCours, value)) { DeclarerCommand.RaiseCanExecuteChanged(); ResoudreCommand.RaiseCanExecuteChanged(); } } }
    public bool RechercheCommandeEnCours { get => _rechercheCommandeEnCours; private set => SetProperty(ref _rechercheCommandeEnCours, value); }
    public string Recherche { get => _recherche; set { if (SetProperty(ref _recherche, value)) { OnPropertyChanged(nameof(TexteActionVide)); _ = RechercherAvecDelaiAsync(); } } }
    public string TicketSaisie { get => _ticketSaisie; set { if (SetProperty(ref _ticketSaisie, value)) { ErreurTicket = string.Empty; if (CommandeConfirmee is not null && !string.Equals(CommandeConfirmee.NumeroTicket, TicketHelper.Normaliser(value), StringComparison.OrdinalIgnoreCase)) CommandeConfirmee = null; } } }
    public string Description { get => _description; set { if (SetProperty(ref _description, value)) { ErreurDeclaration = string.Empty; OnPropertyChanged(nameof(CompteurDescription)); DeclarerCommand.RaiseCanExecuteChanged(); } } }
    public string Resolution { get => _resolution; set { if (SetProperty(ref _resolution, value)) { ErreurResolution = string.Empty; ResoudreCommand.RaiseCanExecuteChanged(); } } }
    public string ErreurTicket { get => _erreurTicket; private set => SetProperty(ref _erreurTicket, value); }
    public string ErreurDeclaration { get => _erreurDeclaration; private set => SetProperty(ref _erreurDeclaration, value); }
    public string ErreurResolution { get => _erreurResolution; private set => SetProperty(ref _erreurResolution, value); }
    public CommandeListeItem? CommandeConfirmee { get => _commandeConfirmee; private set { if (SetProperty(ref _commandeConfirmee, value)) DeclarerCommand.RaiseCanExecuteChanged(); } }
    public TypeIncident? TypeChoisi { get => _typeChoisi; private set { if (SetProperty(ref _typeChoisi, value)) { OnPropertyChanged(nameof(PerteChoisie)); OnPropertyChanged(nameof(DommageChoisi)); OnPropertyChanged(nameof(AutreChoisie)); DeclarerCommand.RaiseCanExecuteChanged(); } } }
    public bool PerteChoisie => TypeChoisi == TypeIncident.Perte;
    public bool DommageChoisi => TypeChoisi == TypeIncident.Dommage;
    public bool AutreChoisie => TypeChoisi == TypeIncident.Autre;
    public string CompteurDescription => $"{Description.Length} / 500";
    public IncidentDetail? Selection { get => _selection; set { if (SetProperty(ref _selection, value)) { if (value is not null) ModeTiroir = "Detail"; else if (ModeTiroir == "Detail") ModeTiroir = null; OnPropertyChanged(nameof(PeutResoudre)); OnPropertyChanged(nameof(AfficherActionResolution)); OnPropertyChanged(nameof(AfficherAvertissementResolution)); ResoudreCommand.RaiseCanExecuteChanged(); VoirCommandeCommand.RaiseCanExecuteChanged(); } } }
    public bool PeutResoudre => Session.UtilisateurCourant?.Role is RoleUtilisateur.Admin or RoleUtilisateur.Caissier;
    public bool AfficherActionResolution => Selection is { Resolu: false } && PeutResoudre;
    public bool AfficherAvertissementResolution => Selection is { Resolu: false } && !PeutResoudre;
    public string? ModeTiroir { get => _modeTiroir; private set { if (SetProperty(ref _modeTiroir, value)) { OnPropertyChanged(nameof(AfficherTiroir)); OnPropertyChanged(nameof(TiroirDeclaration)); OnPropertyChanged(nameof(TiroirDetail)); OnPropertyChanged(nameof(TitreTiroir)); } } }
    public bool AfficherTiroir => ModeTiroir is not null;
    public bool TiroirDeclaration => ModeTiroir == "Declaration";
    public bool TiroirDetail => ModeTiroir == "Detail";
    public int Onglet { get => _onglet; set => SetProperty(ref _onglet, value); }
    public int Ouverts { get => _ouverts; private set { if (SetProperty(ref _ouverts, value)) { OnPropertyChanged(nameof(TexteOngletDeclares)); OnPropertyChanged(nameof(TexteFiltreOuverts)); } } }
    public int Resolus { get => _resolus; private set { if (SetProperty(ref _resolus, value)) OnPropertyChanged(nameof(TexteFiltreResolus)); } }
    public int Abandonnees { get => _abandonnees; private set { if (SetProperty(ref _abandonnees, value)) OnPropertyChanged(nameof(TexteOngletAbandonnes)); } }
    public int JoursAbandon { get => _joursAbandon; private set { if (SetProperty(ref _joursAbandon, value)) OnPropertyChanged(nameof(TexteBandeauAbandon)); } }
    public string TexteOngletDeclares => $"Déclarés ({Ouverts} ouverts)";
    public string TexteOngletAbandonnes => $"Abandonnés ({Abandonnees})";
    public string TexteBandeauAbandon => $"Commandes prêtes depuis plus de {JoursAbandon} jours";
    public string TexteFiltreOuverts => $"Ouverts ({Ouverts})";
    public string TexteFiltreResolus => $"Résolus ({Resolus})";
    public string TitreTiroir => TiroirDeclaration ? "Déclarer un incident" : "Détail de l'incident";
    public string CompteurIncidents => $"{Incidents.Count} incident(s) affiché(s)";
    public FiltreIncident Filtre { get => _filtre; private set { if (_filtre != value) { _filtre = value; OnPropertyChanged(); OnPropertyChanged(nameof(MessageVide)); OnPropertyChanged(nameof(TexteActionVide)); _ = ChargerAsync(); } } }
    public IReadOnlyList<FiltreIncident> Filtres { get; } = Enum.GetValues<FiltreIncident>();
    public string MessageVide => string.IsNullOrWhiteSpace(Recherche) && Filtre == FiltreIncident.Tous ? "Aucun incident n'a encore été déclaré." : "Aucun incident ne correspond à votre recherche.";
    public string? TexteActionVide => string.IsNullOrWhiteSpace(Recherche) && Filtre == FiltreIncident.Tous ? null : "Réinitialiser les filtres";
    public bool AucunIncident => !ChargementInitial && Incidents.Count == 0;
    public int? IncidentMisEnEvidence { get => _incidentMisEnEvidence; private set => SetProperty(ref _incidentMisEnEvidence, value); }

    public void Desactiver()
    {
        App.Parametres.ParametresChanges -= ParametresChanges;
        Interlocked.Increment(ref _versionRecherche);
    }

    public async Task ActualiserAsync() => await ChargerAsync();

    public async Task ChargerAsync()
    {
        if (!App.Auth.PeutAcceder(Ecrans.Incidents)) { EstAutorise = false; NotificationService.Erreur("Accès refusé"); return; }
        var version = Interlocked.Increment(ref _versionChargement);
        if (!_premierChargementTermine) ChargementInitial = true;
        var seulementOuverts = Filtre == FiltreIncident.Ouverts;
        var incidentsTask = App.Incidents.ObtenirTousAsync(seulementOuverts, Recherche);
        var abandonsTask = App.Incidents.ObtenirAbandonneesAsync();
        var comptesTask = App.Incidents.CompterAsync();
        await Task.WhenAll(incidentsTask, abandonsTask, comptesTask);
        if (version != Volatile.Read(ref _versionChargement)) return;
        ChargementInitial = false;
        _premierChargementTermine = true;
        var resultat = incidentsTask.Result;
        ErreurChargement = !resultat.Succes || !abandonsTask.Result.Succes || !comptesTask.Result.Succes;
        if (!resultat.Succes) NotificationService.Erreur(resultat.Message);
        else
        {
            var ancienId = Selection?.Id;
            var lignes = resultat.Valeur ?? [];
            if (Filtre == FiltreIncident.Resolus) lignes = lignes.Where(x => x.Resolu).ToList();
            Remplacer(Incidents, lignes);
            if (ancienId.HasValue) Selection = Incidents.FirstOrDefault(i => i.Id == ancienId.Value);
            OnPropertyChanged(nameof(CompteurIncidents)); OnPropertyChanged(nameof(AucunIncident)); OnPropertyChanged(nameof(MessageVide));
        }
        var abandons = abandonsTask.Result;
        if (abandons.Succes) { Remplacer(CommandesAbandonnees, abandons.Valeur ?? []); Abandonnees = CommandesAbandonnees.Count; }
        else NotificationService.Erreur(abandons.Message);
        if (comptesTask.Result.Succes && comptesTask.Result.Valeur is { } c) { Ouverts = c.Ouverts; Resolus = c.Resolus; Abandonnees = c.Abandonnees; }
        else NotificationService.Erreur(comptesTask.Result.Message);
        if (_ticketInitial is { } ticket) { _ticketInitial = null; TicketSaisie = ticket; await RechercherCommandeAsync(); if (CommandeConfirmee is not null) OuvrirDeclaration(); }
    }

    private async Task RechercherAvecDelaiAsync()
    {
        var version = Interlocked.Increment(ref _versionRecherche);
        await Task.Delay(250);
        if (version == Volatile.Read(ref _versionRecherche)) await ChargerAsync();
    }

    private void OuvrirDeclaration()
    {
        Selection = null; ModeTiroir = "Declaration";
        if (CommandeConfirmee is null && !string.IsNullOrWhiteSpace(TicketSaisie)) _ = RechercherCommandeAsync();
    }

    public async Task RechercherCommandeAsync()
    {
        var version = Interlocked.Increment(ref _versionTicket);
        RechercheCommandeEnCours = true;
        var resultat = await App.Incidents.RechercherCommandeAsync(TicketSaisie);
        if (version != Volatile.Read(ref _versionTicket)) return;
        RechercheCommandeEnCours = false;
        if (!resultat.Succes) { CommandeConfirmee = null; ErreurTicket = resultat.Message; return; }
        CommandeConfirmee = resultat.Valeur;
        TicketSaisie = resultat.Valeur?.NumeroTicket ?? TicketSaisie;
    }

    private bool PeutDeclarer() => !EnvoiEnCours && CommandeConfirmee is not null && TypeChoisi.HasValue && Description.Trim().Length is >= 5 and <= 500;

    private async Task DeclarerAsync()
    {
        if (!PeutDeclarer() || CommandeConfirmee is null || !TypeChoisi.HasValue) return;
        EnvoiEnCours = true;
        try
        {
            var resultat = await App.Incidents.DeclarerAsync(CommandeConfirmee.Id, TypeChoisi.Value, Description);
            if (!resultat.Succes) { ErreurDeclaration = resultat.Message; return; }
            IncidentMisEnEvidence = resultat.Valeur;
            NotificationService.Succes("Incident déclaré");
            ModeTiroir = null; TicketSaisie = string.Empty; Description = string.Empty; TypeChoisi = null; CommandeConfirmee = null;
            await ChargerAsync();
            await Task.Delay(2500);
            IncidentMisEnEvidence = null;
        }
        finally { EnvoiEnCours = false; }
    }

    private async Task ResoudreAsync()
    {
        if (Selection is null || EnvoiEnCours) return;
        EnvoiEnCours = true;
        try
        {
            var resultat = await App.Incidents.ResoudreAsync(Selection.Id, Resolution);
            if (!resultat.Succes) { ErreurResolution = resultat.Message; return; }
            NotificationService.Succes("Incident résolu");
            Resolution = string.Empty;
            await ChargerAsync();
            Selection = Incidents.FirstOrDefault(x => x.Id == Selection?.Id);
        }
        finally { EnvoiEnCours = false; }
    }

    private void VoirCommande()
    {
        if (Selection is { } incident) NavigationService.Naviguer(Ecrans.Commandes, incident.NumeroTicket);
    }

    private void FermerTiroir() { ModeTiroir = null; Selection = null; }

    private void ParametresChanges(object? sender, EventArgs e)
    {
        JoursAbandon = App.Parametres.Courants.JoursAbandon;
        _ = ChargerAsync();
    }

    private static void Remplacer<T>(ObservableCollection<T> cible, IEnumerable<T> source)
    { cible.Clear(); foreach (var item in source) cible.Add(item); }
}
