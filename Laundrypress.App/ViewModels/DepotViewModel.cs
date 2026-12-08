using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using Microsoft.Win32;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Services;
using Laundrypress.App.Views;

namespace Laundrypress.App.ViewModels;

/// <summary>Orchestre les règles de dépôt ; la vue ne conserve que les animations et le focus.</summary>
public sealed class DepotViewModel : ViewModelBase, IDisposable
{
    private readonly DepotBrouillon _brouillon;
    private readonly ParametreDepotClient? _parametreInitial;
    private CancellationTokenSource? _rechercheAnnulee;
    private long _sequenceRecherche;
    private long _sequenceTarif;
    private int _etape;
    private string _rechercheClient = string.Empty;
    private string _nomNouveauClient = string.Empty;
    private string _telephoneNouveauClient = string.Empty;
    private bool _accepteWhatsAppNouveauClient;
    private bool _envoyerFactureWhatsApp;
    private string _etatWhatsApp = string.Empty;
    private int _commandeSuccesId;
    private bool _consentementWhatsAppSucces;
    private bool _factureWhatsAppEnCours;
    private string _erreurNom = string.Empty;
    private string _erreurTelephone = string.Empty;
    private Client? _clientDoublon;
    private bool _creationClientVisible;
    private bool _chargementClient;
    private bool _chargementCatalogue;
    private bool _chargementPhoto;
    private bool _verificationPrix;
    private bool _envoiEnCours;
    private string _erreurChargement = string.Empty;
    private string _erreurAjout = string.Empty;
    private string _erreurPhoto = string.Empty;
    private string _erreurDepot = string.Empty;
    private string _erreurCatalogue = string.Empty;
    private List<TypeVetement> _typesVetement = [];
    private Service? _serviceCourant;
    private TypeVetement? _typeVetementCourant;
    private string _nomArticlePersonnalise = string.Empty;
    private decimal? _prixCourant;
    private int _quantite = 1;
    private string _couleur = string.Empty;
    private string _remarqueArticle = string.Empty;
    private byte[]? _photo;
    private ResultatCreation? _resultat;
    private string _totalBrutTexte = string.Empty;
    private string _sousTotalTexte = string.Empty;
    private string _totalTexte = string.Empty;
    private string _datePrevueTexte = string.Empty;
    private string _texteUrgence = string.Empty;
    private int _pointsAvantRemise;
    private string _texteRemise = string.Empty;
    private string _nomClientSucces = string.Empty;
    private string _telephoneClientSucces = string.Empty;

    private int _revisionFocusType;
    private int _revisionFocusRecherche;

    public DepotViewModel(ParametreDepotClient? parametre = null) : this(App.BrouillonDepot, parametre) { }

    public DepotViewModel(DepotBrouillon brouillon, ParametreDepotClient? parametre = null)
    {
        _brouillon = brouillon ?? throw new ArgumentNullException(nameof(brouillon));
        _parametreInitial = parametre;
        _brouillon.PropertyChanged += BrouillonChange;
        _brouillon.Lignes.CollectionChanged += LignesChangees;
        Clients = [];
        TypesVetement = [];
        Services = [];
        AjouterLigneCommand = new RelayCommand(AjouterLigne, CanAjouterLigne);
        RetirerLigneCommand = new RelayCommand(p => { if (p is LigneBrouillon l) { _brouillon.RetirerLigne(_brouillon.Lignes.IndexOf(l)); Recalculer(); } });
        ChoisirClientCommand = new RelayCommand(p => { if (p is Client c) ChoisirClient(c); });
        CreerClientCommand = new RelayCommand(() => _ = CreerClientAsync(), () => !ChargementClient);
        AnnulerCreationClientCommand = new RelayCommand(() => CreationClientVisible = false);
        OuvrirNouveauClientCommand = new RelayCommand(OuvrirNouveauClient);
        UtiliserClientDoublonCommand = new RelayCommand(() => { if (ClientDoublon is not null) ChoisirClient(ClientDoublon); });
        SuivantCommand = new RelayCommand(Avancer, CanSuivant);
        RetourCommand = new RelayCommand(() => ChangerEtape(Math.Max(0, Etape - 1)), () => Etape > 0 && !EnvoiEnCours);
        AnnulerDepotCommand = new RelayCommand(AnnulerDepot);
        AjouterPhotoCommand = new RelayCommand(() => _ = AjouterPhotoAsync(), () => !ChargementPhoto);
        RetirerPhotoCommand = new RelayCommand(() => { Photo = null; ErreurPhoto = string.Empty; });
        OuvrirPhotoCommand = new RelayCommand(p => OuvrirPhoto(p as byte[]));
        ValiderDepotCommand = new RelayCommand(() => _ = ValiderDepotAsync(), () => PeutValider && !EnvoiEnCours && !Succes);
        ReessayerCommand = new RelayCommand(() => _ = ChargerAsync(_parametreInitial));
        ImprimerTicketCommand = new RelayCommand(() => _ = ImprimerTicketAsync(), () => Succes && Resultat?.CommandeId > 0);
        FactureCommand = new RelayCommand(() => _ = GenererFactureAsync(), () => Succes && Resultat?.CommandeId > 0 && PeutVoirFacture && !FactureEnCours);
        VoirCommandesCommand = new RelayCommand(() => NavigationService.Naviguer(Ecrans.Commandes), () => Succes);
        NouveauDepotCommand = new RelayCommand(CommencerNouveauDepot, () => Succes);
        ConsentementWhatsAppCommand = new RelayCommand(async () => await AccepterConsentementWhatsAppAsync(), () => _brouillon.ClientId.HasValue && !_brouillon.ClientAccepteWhatsApp);
        EnvoyerFactureWhatsAppCommand = new RelayCommand(async () => await EnvoyerFactureWhatsAppAsync(), () => Succes && EnvoyerFactureWhatsApp && !FactureWhatsAppEnCours);
        ChangerClientCommand = new RelayCommand(() => ChangerEtape(0), () => ClientSelectionne);
        _etape = _brouillon.EtapeMaximaleAtteignable;
        _ = ChargerAsync(_parametreInitial);
    }

    public ObservableCollection<Client> Clients { get; }
    public ObservableCollection<TypeVetement> TypesVetement { get; }
    public ObservableCollection<Service> Services { get; }
    public IReadOnlyList<string> Etapes => EtapesDepot.Libelles;
    public DepotBrouillon Brouillon => _brouillon;
    public int Etape { get => _etape; private set { if (SetProperty(ref _etape, value)) { NotifierEtapes(); RecalculerCommandes(); } } }
    public int EtapeMaximaleAtteignable => _brouillon.EtapeMaximaleAtteignable;
    public string RechercheClient { get => _rechercheClient; set { if (SetProperty(ref _rechercheClient, value)) _ = RechercherClientsAsync(); } }
    public string NomNouveauClient { get => _nomNouveauClient; set => SetProperty(ref _nomNouveauClient, value); }
    public string TelephoneNouveauClient { get => _telephoneNouveauClient; set { SetProperty(ref _telephoneNouveauClient, value); ClientDoublon = null; } }
    public bool AccepteWhatsAppNouveauClient { get=>_accepteWhatsAppNouveauClient; set=>SetProperty(ref _accepteWhatsAppNouveauClient,value); }
    public bool EnvoyerFactureWhatsApp { get=>_envoyerFactureWhatsApp; set { if(!_brouillon.ClientAccepteWhatsApp && value)return; if(SetProperty(ref _envoyerFactureWhatsApp,value)) EnvoyerFactureWhatsAppCommand?.RaiseCanExecuteChanged(); } }
    public string EtatWhatsApp { get=>_etatWhatsApp; private set=>SetProperty(ref _etatWhatsApp,value); }
    public bool FactureWhatsAppEnCours { get=>_factureWhatsAppEnCours; private set { if(SetProperty(ref _factureWhatsAppEnCours,value)) EnvoyerFactureWhatsAppCommand?.RaiseCanExecuteChanged(); } }
    public bool PeutEnvoyerFactureWhatsApp => App.Auth.PeutAcceder(Ecrans.Retrait) && (Succes ? _consentementWhatsAppSucces : _brouillon.ClientAccepteWhatsApp);
    public bool ClientAccepteWhatsApp => Succes ? _consentementWhatsAppSucces : _brouillon.ClientAccepteWhatsApp;
    public bool EstModeApiWhatsApp => App.Config.ObtenirWhatsApp().Mode == ModeWhatsApp.Api;
    public string ErreurNom { get => _erreurNom; private set => SetProperty(ref _erreurNom, value); }
    public string ErreurTelephone { get => _erreurTelephone; private set => SetProperty(ref _erreurTelephone, value); }
    public Client? ClientDoublon { get => _clientDoublon; private set { if (SetProperty(ref _clientDoublon, value)) OnPropertyChanged(nameof(TexteClientDoublon)); } }
    public string TexteClientDoublon => ClientDoublon is null ? string.Empty : $"Utiliser {ClientDoublon.Nom}";
    public bool CreationClientVisible { get => _creationClientVisible; private set => SetProperty(ref _creationClientVisible, value); }
    public bool ChargementClient { get => _chargementClient; private set => SetProperty(ref _chargementClient, value); }
    public bool ChargementCatalogue { get => _chargementCatalogue; private set => SetProperty(ref _chargementCatalogue, value); }
    public bool ChargementPhoto { get => _chargementPhoto; private set => SetProperty(ref _chargementPhoto, value); }
    public bool EnvoiEnCours { get => _envoiEnCours; private set { if (SetProperty(ref _envoiEnCours, value)) RecalculerCommandes(); } }
    public string ErreurChargement { get => _erreurChargement; private set => SetProperty(ref _erreurChargement, value); }
    public string ErreurAjout { get => _erreurAjout; private set => SetProperty(ref _erreurAjout, value); }
    public string ErreurPhoto { get => _erreurPhoto; private set => SetProperty(ref _erreurPhoto, value); }
    public string ErreurDepot { get => _erreurDepot; private set => SetProperty(ref _erreurDepot, value); }
    public string ErreurCatalogue { get => _erreurCatalogue; private set => SetProperty(ref _erreurCatalogue, value); }
    public Client? ClientChoisi => _brouillon.ClientId is null ? null : new Client { Id = _brouillon.ClientId.Value, Nom = _brouillon.ClientNom, Telephone = _brouillon.ClientTelephone, PointsFidelite = _brouillon.ClientPoints };
    public bool ClientSelectionne => _brouillon.ClientId.HasValue;
    public string NomClient => Succes ? _nomClientSucces : _brouillon.ClientNom;
    public string TelephoneClient => TelephoneHelper.Formater(Succes ? _telephoneClientSucces : _brouillon.ClientTelephone);
    public int PointsClient => _brouillon.ClientPoints;
    public bool BrouillonNonVide => ClientSelectionne || _brouillon.Lignes.Count > 0;
    public bool PeutValider => _brouillon.PeutValider;
    public bool PeutAvancer => !EnvoiEnCours && (Etape == 0 ? ClientSelectionne : Etape == 1 ? _brouillon.Lignes.Count > 0 : PeutValider);
    public bool UtiliserPointsFidelite
    {
        get => _brouillon.UtiliserPointsFidelite;
        set { _brouillon.DefinirFidelite(value, App.Parametres.Courants.SeuilPointsRemise); Recalculer(); }
    }
    public string TexteInterrupteurFidelite => $"Utiliser la remise fidélité de {App.Parametres.Courants.RemiseFidelitePourcent} % (consomme {App.Parametres.Courants.SeuilPointsRemise} points)";
    public bool AfficherResume => Etape is 1 or 2;
    public string ExplicationSuivant => Etape == 0 && !ClientSelectionne ? "Choisissez un client pour continuer." : Etape == 1 && _brouillon.Lignes.Count == 0 ? "Ajoutez au moins un article pour continuer." : string.Empty;
    public string TexteCompteur => _brouillon.Lignes.Count == 1 ? "1 article" : $"{_brouillon.Lignes.Count} articles";
    public string TotalBrutTexte { get => _totalBrutTexte; private set => SetProperty(ref _totalBrutTexte, value); }
    public string SousTotalTexte { get => _sousTotalTexte; private set => SetProperty(ref _sousTotalTexte, value); }
    public string TotalTexte { get => _totalTexte; private set => SetProperty(ref _totalTexte, value); }
    public string DatePrevueTexte { get => _datePrevueTexte; private set => SetProperty(ref _datePrevueTexte, value); }
    public string TexteUrgence { get => _texteUrgence; private set => SetProperty(ref _texteUrgence, value); }
    public int PointsAvantRemise { get => _pointsAvantRemise; private set => SetProperty(ref _pointsAvantRemise, value); }
    public string TexteRemise { get => _texteRemise; private set => SetProperty(ref _texteRemise, value); }
    public bool PeutUtiliserFidelite => App.Fidelite.PeutUtiliserRemise(PointsClient);
    public bool AfficherLignes => _brouillon.Lignes.Count > 0;
    public long RevisionArticles { get; private set; }
    public bool AfficherErreurChargement => !string.IsNullOrWhiteSpace(ErreurChargement);
    public bool AfficherErreurCatalogue => !string.IsNullOrWhiteSpace(ErreurCatalogue);
    public bool Succes => Resultat?.Succes == true;
    public ResultatCreation? Resultat { get => _resultat; private set { if (SetProperty(ref _resultat, value)) { OnPropertyChanged(nameof(Succes)); RecalculerCommandes(); } } }
    public string NumeroTicket => Resultat?.NumeroTicket ?? string.Empty;
    public string TotalSucces => MonnaieHelper.Formater(Resultat?.MontantTotal ?? 0, App.Parametres.Courants.Devise);
    public string DateSucces => Resultat?.DatePrevue is DateTime date ? FormatDate.Court(date) : string.Empty;

    public RelayCommand AjouterLigneCommand { get; }
    public RelayCommand RetirerLigneCommand { get; }
    public RelayCommand ChoisirClientCommand { get; }
    public RelayCommand CreerClientCommand { get; }
    public RelayCommand AnnulerCreationClientCommand { get; }
    public RelayCommand OuvrirNouveauClientCommand { get; }
    public RelayCommand UtiliserClientDoublonCommand { get; }
    public RelayCommand SuivantCommand { get; }
    public RelayCommand RetourCommand { get; }
    public RelayCommand AnnulerDepotCommand { get; }
    public RelayCommand AjouterPhotoCommand { get; }
    public RelayCommand RetirerPhotoCommand { get; }
    public RelayCommand OuvrirPhotoCommand { get; }
    public RelayCommand ValiderDepotCommand { get; }
    public RelayCommand ReessayerCommand { get; }
    public RelayCommand ImprimerTicketCommand { get; }
    public RelayCommand FactureCommand { get; }
    public bool PeutVoirFacture => App.Auth.PeutVoirRecette();
    private bool _factureEnCours;
    public bool FactureEnCours { get => _factureEnCours; private set { if (SetProperty(ref _factureEnCours, value)) FactureCommand.RaiseCanExecuteChanged(); } }
    public RelayCommand VoirCommandesCommand { get; }
    public RelayCommand NouveauDepotCommand { get; }
    public RelayCommand ConsentementWhatsAppCommand { get; }
    public RelayCommand EnvoyerFactureWhatsAppCommand { get; }
    public RelayCommand ChangerClientCommand { get; }

    public TypeVetement? TypeVetementCourant
    {
        get => _typeVetementCourant;
        set
        {
            if (!SetProperty(ref _typeVetementCourant, value)) return;
            OnPropertyChanged(nameof(TypeVetementAutre));
            if (!TypeVetementAutre) NomArticlePersonnalise=string.Empty;
            OnPropertyChanged(nameof(PeutAjouterLigne)); AjouterLigneCommand.RaiseCanExecuteChanged();
            _ = MettreAJourPrixAsync();
        }
    }
    public bool TypeVetementAutre => string.Equals(TypeVetementCourant?.Nom,"Autre",StringComparison.OrdinalIgnoreCase);
    public string NomArticlePersonnalise { get=>_nomArticlePersonnalise; set { if(SetProperty(ref _nomArticlePersonnalise,Troncature(value,60))){OnPropertyChanged(nameof(PeutAjouterLigne));AjouterLigneCommand.RaiseCanExecuteChanged();} } }
    public Service? ServiceCourant { get => _serviceCourant; set { if (SetProperty(ref _serviceCourant, value)) _ = MettreAJourPrixAsync(); } }
    public decimal? PrixCourant { get => _prixCourant; private set { if (SetProperty(ref _prixCourant, value)) { OnPropertyChanged(nameof(TextePrix)); OnPropertyChanged(nameof(PeutAjouterLigne)); AjouterLigneCommand.RaiseCanExecuteChanged(); } } }
    public string TextePrix => _verificationPrix ? "Lecture du tarif…" : PrixCourant is decimal prix ? $"Prix unitaire : {MonnaieHelper.Formater(prix, App.Parametres.Courants.Devise)}" : string.Empty;
    public bool PeutAjouterLigne => PrixCourant.HasValue && !ChargementCatalogue && !_verificationPrix && (!TypeVetementAutre || !string.IsNullOrWhiteSpace(NomArticlePersonnalise));
    public int Quantite { get => _quantite; set => SetProperty(ref _quantite, Bornes.Limiter(value, 1, 999)); }
    public string Couleur { get => _couleur; set => SetProperty(ref _couleur, Troncature(value, 40)); }
    public string RemarqueArticle { get => _remarqueArticle; set => SetProperty(ref _remarqueArticle, Troncature(value, 120)); }
    public byte[]? Photo { get => _photo; private set { if (SetProperty(ref _photo, value)) OnPropertyChanged(nameof(AfficherPhoto)); } }
    public bool AfficherPhoto => Photo is { Length: > 0 };
    public bool EstEtapeClient => Etape == 0;
    public bool EstEtapeArticles => Etape == 1;
    public bool EstEtapeRecapitulatif => Etape == 2 && !Succes;
    public string TexteBoutonSuivant => Etape == 2 ? "Valider le dépôt" : "Suivant";
    public int RevisionFocusType => _revisionFocusType;
    public int RevisionFocusRecherche => _revisionFocusRecherche;

    public void OuvrirNouveauClient() { CreationClientVisible = true; NomNouveauClient = string.Empty; TelephoneNouveauClient = string.Empty; AccepteWhatsAppNouveauClient = false; ErreurNom = ErreurTelephone = string.Empty; }
    public void NaviguerEtape(int etape) { if (etape < Etape && etape <= EtapeMaximaleAtteignable) ChangerEtape(etape); }

    private async Task ChargerAsync(ParametreDepotClient? parametre = null)
    {
        if (!App.Auth.PeutAcceder(Ecrans.Depot)) { ErreurChargement = "Accès refusé"; return; }
        ErreurChargement = string.Empty;
        ChargementCatalogue = true;
        try
        {
            var catalogue = await Task.Run(() => (Services: App.Tarifs.ObtenirServices(true), Types: App.Tarifs.ObtenirTypesVetement()));
            Services.Clear(); foreach (var service in catalogue.Services.Where(s => s.Actif)) Services.Add(service);
            TypesVetement.Clear(); foreach (var type in catalogue.Types.OrderBy(t=>string.Equals(t.Nom,"Autre",StringComparison.OrdinalIgnoreCase)?1:0).ThenBy(t=>t.Nom,StringComparer.CurrentCultureIgnoreCase)) TypesVetement.Add(type);
            ErreurCatalogue = string.Empty;
            try
            {
                var retirees = _brouillon.Repricer(App.Tarifs.ObtenirPrixPourDepot);
                if (retirees.Count > 0) NotificationService.Info($"{retirees.Count} article(s) retiré(s) : service plus proposé");
            }
            catch (Exception ex) { Journal.Erreur("Impossible de vérifier les tarifs du brouillon de dépôt", ex); ErreurCatalogue = "Impossible de vérifier les tarifs. Réessayez."; }
        }
        catch (Exception ex) { Journal.Erreur("Impossible de charger le catalogue pour le dépôt", ex); ErreurCatalogue = "Impossible de charger les tarifs. Vérifiez la connexion puis réessayez."; }
        finally { ChargementCatalogue = false; }

        await ChargerClientsAsync();
        if (parametre is not null)
        {
            var resultat = await Task.Run(() => App.Clients.ObtenirParId(parametre.ClientId));
            if (resultat.Succes && resultat.Valeur is not null) { ChoisirClient(resultat.Valeur); ChangerEtape(1); }
            else ErreurChargement = resultat.Message.Length == 0 ? "Client introuvable. Réessayez." : resultat.Message;
        }
        else Etape = Math.Min(_brouillon.EtapeMaximaleAtteignable, Math.Max(0, Etape));
        Recalculer();
    }

    private async Task ChargerClientsAsync()
    {
        var sequence = Interlocked.Increment(ref _sequenceRecherche);
        _rechercheAnnulee?.Cancel();
        _rechercheAnnulee?.Dispose();
        var cts = _rechercheAnnulee = new CancellationTokenSource();
        ChargementClient = true;
        try
        {
            var recherche = await Task.Run(() => App.Clients.Rechercher(RechercheClient, 20), cts.Token);
            if (sequence != _sequenceRecherche || cts.IsCancellationRequested) return;
            if (!recherche.Succes) { ErreurChargement = recherche.Message; return; }
            Clients.Clear(); foreach (var client in recherche.Clients) Clients.Add(client);
            ErreurChargement = string.Empty;
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            if (sequence == _sequenceRecherche)
            {
                Journal.Erreur("Impossible de charger les clients pour le dépôt", ex);
                ErreurChargement = "Impossible de charger les clients. Vérifiez la connexion puis réessayez.";
            }
        }
        finally { if (sequence == _sequenceRecherche) ChargementClient = false; }
    }

    private async Task RechercherClientsAsync()
    {
        var sequence = Interlocked.Increment(ref _sequenceRecherche);
        _rechercheAnnulee?.Cancel(); _rechercheAnnulee?.Dispose();
        var cts = _rechercheAnnulee = new CancellationTokenSource();
        try
        {
            ChargementClient = true;
            await Task.Delay(250, cts.Token);
            var resultat = await Task.Run(() => App.Clients.Rechercher(RechercheClient, 20), cts.Token);
            if (sequence != _sequenceRecherche || cts.IsCancellationRequested) return;
            if (!resultat.Succes) { ErreurChargement = resultat.Message; return; }
            Clients.Clear(); foreach (var client in resultat.Clients) Clients.Add(client);
            ErreurChargement = string.Empty;
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { Journal.Erreur("Échec de la recherche de clients du dépôt", ex); ErreurChargement = "Impossible de rechercher les clients. Vérifiez la connexion."; }
        finally { if (sequence == _sequenceRecherche) ChargementClient = false; }
    }

    private void ChoisirClient(Client client) { _brouillon.ChoisirClient(client); EnvoyerFactureWhatsApp=client.AccepteWhatsApp; CreationClientVisible = false; ChangerEtape(1); Recalculer(); }

    private async Task AccepterConsentementWhatsAppAsync()
    {
        if (_brouillon.ClientId is not int id || !MessageService.Confirmer("Le client accepte de recevoir ses factures et rappels par WhatsApp. Enregistrer ce consentement ?")) return;
        var resultat=await App.Clients.DefinirConsentementAsync(id,true);
        if(!resultat.Succes){NotificationService.Erreur(resultat.Message);return;}
        var client=App.Clients.ObtenirParId(id).Valeur;
        if(client is not null)_brouillon.ChoisirClient(client);
        EnvoyerFactureWhatsApp=true;
        OnPropertyChanged(nameof(ClientAccepteWhatsApp)); OnPropertyChanged(nameof(PeutEnvoyerFactureWhatsApp));
        NotificationService.Succes("Consentement enregistré");
    }

    private async Task CreerClientAsync()
    {
        ErreurNom = ErreurTelephone = string.Empty; ClientDoublon = null;
        if (string.IsNullOrWhiteSpace(NomNouveauClient)) { ErreurNom = "Le nom est obligatoire"; return; }
        if (string.IsNullOrWhiteSpace(TelephoneNouveauClient)) { ErreurTelephone = "Le téléphone est obligatoire"; return; }
        ChargementClient = true;
        try
        {
            var resultat = await Task.Run(() => App.Clients.Ajouter(new Client { Nom = NomNouveauClient, Telephone = TelephoneNouveauClient, AccepteWhatsApp = AccepteWhatsAppNouveauClient }));
            if (!resultat.Succes)
            {
                ErreurNom = resultat.Erreurs.GetValueOrDefault(nameof(Client.Nom), string.Empty);
                ErreurTelephone = resultat.Erreurs.GetValueOrDefault(nameof(Client.Telephone), resultat.Message);
                if (resultat.Message.StartsWith("Ce numéro appartient déjà à ", StringComparison.Ordinal))
                    ClientDoublon = await App.Clients.ObtenirParTelephoneAsync(TelephoneNouveauClient);
                return;
            }
            if (resultat.Client is not null) { ChoisirClient(resultat.Client); NotificationService.Succes("Client créé et sélectionné"); }
        }
        catch (Exception ex) { Journal.Erreur("Impossible de créer le client depuis le dépôt", ex); ErreurNom = "Impossible de créer le client. Vérifiez la connexion."; }
        finally { ChargementClient = false; }
    }

    private async Task MettreAJourPrixAsync()
    {
        var sequence = Interlocked.Increment(ref _sequenceTarif);
        PrixCourant = null; ErreurAjout = string.Empty;
        _verificationPrix = TypeVetementCourant is not null && ServiceCourant is not null;
        OnPropertyChanged(nameof(TextePrix)); OnPropertyChanged(nameof(PeutAjouterLigne));
        if (TypeVetementCourant is null || ServiceCourant is null) { _verificationPrix = false; return; }
        var typeId = TypeVetementCourant.Id;
        var serviceId = ServiceCourant.Id;
        try
        {
            var prix = await Task.Run(() => App.Tarifs.ObtenirPrixPourDepot(serviceId, typeId));
            if (sequence != _sequenceTarif) return;
            PrixCourant = prix;
            if (PrixCourant is null) ErreurAjout = "Ce service n'a pas encore de tarif de référence. Définissez un prix dans Tarifs.";
        }
        catch (Exception ex)
        {
            if (sequence == _sequenceTarif)
            {
                Journal.Erreur("Impossible de lire le tarif de l'article", ex);
                ErreurCatalogue = "Impossible de lire ce tarif. Réessayez.";
            }
        }
        finally
        {
            if (sequence == _sequenceTarif)
            {
                _verificationPrix = false;
                OnPropertyChanged(nameof(TextePrix)); OnPropertyChanged(nameof(PeutAjouterLigne));
                AjouterLigneCommand.RaiseCanExecuteChanged();
            }
        }
    }

    private bool CanAjouterLigne() => PeutAjouterLigne && TypeVetementCourant is not null && ServiceCourant is not null;

    private void AjouterLigne()
    {
        if (!CanAjouterLigne() || TypeVetementCourant is null || ServiceCourant is null || PrixCourant is null) return;
        var resultat = _brouillon.AjouterLigne(new LigneBrouillon
        {
            TypeVetementId = TypeVetementCourant.Id, TypeVetementNom = TypeVetementAutre ? NomArticlePersonnalise.Trim() : TypeVetementCourant.Nom,
            LibellePersonnalise = TypeVetementAutre ? NomArticlePersonnalise.Trim() : null,
            ServiceId = ServiceCourant.Id, ServiceNom = ServiceCourant.Nom,
            Quantite = Quantite, PrixUnitaire = PrixCourant.Value, Couleur = VideSiBlanc(Couleur),
            Remarque = VideSiBlanc(RemarqueArticle), Photo = Photo
        });
        if (!resultat.Succes) { ErreurAjout = resultat.Message; return; }
        TypeVetementCourant = null; NomArticlePersonnalise=string.Empty; ServiceCourant = null; Quantite = 1; Couleur = RemarqueArticle = string.Empty; Photo = null;
        Recalculer();
        _revisionFocusType++;
        OnPropertyChanged(nameof(RevisionFocusType));
    }

    private async Task AjouterPhotoAsync()
    {
        var dialogue = new OpenFileDialog { Title = "Choisir une photo", Filter = "Images|*.jpg;*.jpeg;*.png;*.bmp;*.gif", CheckFileExists = true };
        if (dialogue.ShowDialog() != true) return;
        if (!ImageHelper.ExtensionAcceptee(dialogue.FileName)) { ErreurPhoto = "Format d'image non pris en charge"; return; }
        ChargementPhoto = true; ErreurPhoto = string.Empty;
        try { Photo = await ImageHelper.RedimensionnerFichierAsync(dialogue.FileName); }
        catch (Exception ex) { Journal.Erreur("Impossible de charger la photo de l'article", ex); ErreurPhoto = ex.Message; }
        finally { ChargementPhoto = false; }
    }

    private void OuvrirPhoto(byte[]? octets)
    {
        if (octets is null) return;
        var convertisseur = new OctetsVersImageConverter();
        if (convertisseur.Convert(octets, typeof(System.Windows.Media.Imaging.BitmapImage), 512, System.Globalization.CultureInfo.CurrentCulture) is System.Windows.Media.Imaging.BitmapImage image)
            new ApercuPhotoWindow(image) { Owner = Application.Current.MainWindow }.ShowDialog();
    }

    private void Avancer()
    {
        if (Etape < EtapeMaximaleAtteignable) ChangerEtape(Etape + 1);
        else if (Etape == 2) _ = ValiderDepotAsync();
    }

    private bool CanSuivant() => !EnvoiEnCours && (Etape == 2 ? PeutValider : Etape == 0 ? ClientSelectionne : _brouillon.Lignes.Count > 0);

    private void ChangerEtape(int etape)
    {
        var cible = Bornes.Limiter(etape, 0, 2);
        if (cible > EtapeMaximaleAtteignable) return;
        Etape = cible; Recalculer();
    }

    private void AnnulerDepot()
    {
        if (BrouillonNonVide && !MessageService.Confirmer("Abandonner ce dépôt ?")) return;
        _brouillon.Reinitialiser(); Resultat = null; ErreurDepot = string.Empty; Etape = 0; _ = ChargerClientsAsync();
    }

    private async Task ValiderDepotAsync()
    {
        if (!PeutValider || EnvoiEnCours || Succes) return;
        EnvoiEnCours = true; ErreurDepot = string.Empty;
        try
        {
            var resultat = await App.Commandes.CreerAsync(_brouillon.VersNouvelleCommande());
            if (!resultat.Succes) { ErreurDepot = resultat.Message; NotificationService.Erreur(resultat.Message); return; }
            _nomClientSucces = _brouillon.ClientNom;
            _telephoneClientSucces = _brouillon.ClientTelephone;
            _commandeSuccesId = resultat.CommandeId;
            _consentementWhatsAppSucces = _brouillon.ClientAccepteWhatsApp;
            var envoyerAutomatiquement = EnvoyerFactureWhatsApp && EstModeApiWhatsApp;
            Resultat = resultat;
            _brouillon.Reinitialiser();
            OnPropertyChanged(nameof(NomClient)); OnPropertyChanged(nameof(TelephoneClient)); OnPropertyChanged(nameof(PointsClient));
            OnPropertyChanged(nameof(TotalSucces)); OnPropertyChanged(nameof(DateSucces));
            NotificationService.Succes("Dépôt enregistré");
            if (envoyerAutomatiquement) await EnvoyerFactureWhatsAppAsync();
        }
        catch (Exception ex) { Journal.Erreur("Échec inattendu du dépôt", ex); ErreurDepot = "Impossible d'enregistrer le dépôt. Vérifiez la connexion puis réessayez."; NotificationService.Erreur(ErreurDepot); }
        finally { EnvoiEnCours = false; }
    }

    private async Task EnvoyerFactureWhatsAppAsync()
    {
        if (_commandeSuccesId <= 0 || !PeutEnvoyerFactureWhatsApp || FactureWhatsAppEnCours) return;
        FactureWhatsAppEnCours=true; EtatWhatsApp="Envoi de la facture par WhatsApp…";
        try { var r=await App.NotificationsClients.EnvoyerFactureAsync(_commandeSuccesId); EtatWhatsApp=r.Message; }
        catch(Exception ex){Journal.Erreur("Échec d'envoi de facture par WhatsApp",ex);EtatWhatsApp="Échec de l'envoi. Réessayez.";}
        finally { FactureWhatsAppEnCours=false; }
    }

    private async Task ImprimerTicketAsync()
    {
        if (Resultat is null) return;
        try
        {
            var detail = await App.Commandes.ObtenirDetailAsync(Resultat.CommandeId);
            if (!detail.Succes || detail.Valeur is null) { NotificationService.Erreur(detail.Message); return; }
            var modele = TicketService.ConstruireModele(detail.Valeur, App.Parametres.Courants);
            var fenetre = new TicketApercuWindow(() => TicketService.GenererFlowDocument(modele), $"Ticket {modele.NumeroTicket}") { Owner = Application.Current.MainWindow };
            fenetre.ShowDialog();
        }
        catch (Exception ex) { Journal.Erreur("Impossible d'ouvrir le ticket après le dépôt", ex); NotificationService.Erreur("Impossible de charger le ticket. Réessayez."); }
    }

    private async Task GenererFactureAsync()
    {
        if (Resultat?.CommandeId is not > 0 || !PeutVoirFacture || FactureEnCours) return;
        FactureEnCours = true;
        try
        {
            var resultat = await App.Factures.SauvegarderAsync(Resultat.CommandeId);
            if (resultat.Succes) NotificationService.Succes("Facture enregistrée", "Ouvrir le dossier", () => FactureService.OuvrirDossier(resultat.Valeur)); else NotificationService.Erreur(resultat.Message);
        }
        catch (Exception ex) { Journal.Erreur("Création de la facture impossible", ex); NotificationService.Erreur("Impossible de créer la facture."); }
        finally { FactureEnCours = false; }
    }

    private void CommencerNouveauDepot()
    {
        _brouillon.Reinitialiser(); Resultat = null; ErreurDepot = string.Empty; Etape = 0; RechercheClient = string.Empty; _ = ChargerClientsAsync();
        _revisionFocusRecherche++;
        OnPropertyChanged(nameof(RevisionFocusRecherche));
    }

    private void Recalculer()
    {
        OnPropertyChanged(nameof(ClientChoisi)); OnPropertyChanged(nameof(ClientSelectionne)); OnPropertyChanged(nameof(NomClient));
        OnPropertyChanged(nameof(TelephoneClient)); OnPropertyChanged(nameof(PointsClient)); OnPropertyChanged(nameof(PeutValider));
        OnPropertyChanged(nameof(UtiliserPointsFidelite)); OnPropertyChanged(nameof(TexteInterrupteurFidelite)); OnPropertyChanged(nameof(AfficherResume));
        OnPropertyChanged(nameof(PeutAvancer)); OnPropertyChanged(nameof(ExplicationSuivant)); OnPropertyChanged(nameof(TexteCompteur));
        OnPropertyChanged(nameof(AfficherLignes)); OnPropertyChanged(nameof(PeutUtiliserFidelite)); OnPropertyChanged(nameof(EtapeMaximaleAtteignable));
        TotalBrutTexte = MonnaieHelper.Formater(_brouillon.CalculerBrut(), App.Parametres.Courants.Devise);
        var points = PointsClient;
        var eligibles = App.Fidelite.PeutUtiliserRemise(points);
        _brouillon.DefinirFidelite(_brouillon.UtiliserPointsFidelite, App.Parametres.Courants.SeuilPointsRemise);
        PointsAvantRemise = App.Fidelite.PointsAvantRemise(points);
        var remise = eligibles && _brouillon.UtiliserPointsFidelite ? App.Fidelite.ObtenirRemisePourcent(points) : 0m;
        TexteRemise = remise > 0 ? $"Remise de fidélité -{remise:0.##} %" : string.Empty;
        var lignes = _brouillon.Lignes.Select(l => (l.Quantite, l.PrixUnitaire));
        var detail = App.Commandes.CalculerDetail(lignes, _brouillon.Urgent, remise);
        SousTotalTexte = MonnaieHelper.Formater(detail.Brut, App.Parametres.Courants.Devise);
        TotalTexte = MonnaieHelper.Formater(detail.Total, App.Parametres.Courants.Devise);
        var maintenant = DateTime.Now;
        var date = App.Commandes.CalculerDatePrevue(maintenant, _brouillon.Urgent);
        DatePrevueTexte = FormatDate.Court(date);
        TexteUrgence = $"+{App.Parametres.Courants.SupplementUrgencePourcent} % et prête le {DatePrevueTexte}";
        OnPropertyChanged(nameof(PeutValider)); OnPropertyChanged(nameof(PeutAvancer));
        RecalculerCommandes();
    }

    private void BrouillonChange(object? sender, System.ComponentModel.PropertyChangedEventArgs e) { Recalculer(); }
    private void LignesChangees(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RevisionArticles++;
        OnPropertyChanged(nameof(RevisionArticles));
    }
    private void NotifierEtapes() { OnPropertyChanged(nameof(EstEtapeClient)); OnPropertyChanged(nameof(EstEtapeArticles)); OnPropertyChanged(nameof(EstEtapeRecapitulatif)); OnPropertyChanged(nameof(PeutAvancer)); OnPropertyChanged(nameof(ExplicationSuivant)); OnPropertyChanged(nameof(TexteBoutonSuivant)); }
    private void RecalculerCommandes() { SuivantCommand.RaiseCanExecuteChanged(); RetourCommand.RaiseCanExecuteChanged(); ValiderDepotCommand.RaiseCanExecuteChanged(); ImprimerTicketCommand.RaiseCanExecuteChanged(); FactureCommand.RaiseCanExecuteChanged(); VoirCommandesCommand.RaiseCanExecuteChanged(); NouveauDepotCommand.RaiseCanExecuteChanged(); ChangerClientCommand.RaiseCanExecuteChanged(); }
    private static string Troncature(string? valeur, int maximum) => (valeur ?? string.Empty)[..Math.Min((valeur ?? string.Empty).Length, maximum)];
    private static string? VideSiBlanc(string valeur) => string.IsNullOrWhiteSpace(valeur) ? null : valeur.Trim();
    public void Dispose() { _rechercheAnnulee?.Cancel(); _rechercheAnnulee?.Dispose(); _brouillon.PropertyChanged -= BrouillonChange; _brouillon.Lignes.CollectionChanged -= LignesChangees; }
}
