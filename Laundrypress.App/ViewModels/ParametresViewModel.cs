using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Net.Http;
using Dapper;
using Microsoft.Win32;
using Laundrypress.App.Data;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Services;
using Laundrypress.App.Views;

namespace Laundrypress.App.ViewModels;

/// <summary>
/// ViewModel de l'écran Paramètres (M12).
/// Gère les quatre cartes : identité, règles, serveur et sauvegarde.
/// </summary>
public class ParametresViewModel : ViewModelBase
{
    private readonly IParametresService _parametresService;
    private readonly AuthService _auth;
    private readonly ConfigService _configService;
    private readonly DbConnectionFactory _fabrique;
    private readonly SauvegardeService _sauvegardeService;
    private readonly DonneesDemoService _donneesDemoService;
    private readonly Func<Task<string>> _lireVersionSchema;
    private ConfigurationWhatsApp _configurationWhatsApp = new();
    private bool _afficherJetonWhatsApp;
    private string _messageWhatsApp = string.Empty;
    private string _numeroTestWhatsApp = string.Empty;
    private bool _testWhatsAppEnCours;

    // --- Carte identité ---
    private string _nomPressing = string.Empty;
    private string _adresse = string.Empty;
    private string _telephone = string.Empty;
    private string _devise = string.Empty;
    private string _erreurNomPressing = string.Empty;
    private string _erreurAdresse = string.Empty;
    private string _erreurTelephone = string.Empty;
    private string _erreurDevise = string.Empty;
    private string _emailFacture = string.Empty, _niuFacture = string.Empty, _rccmFacture = string.Empty, _mentionLegaleFacture = string.Empty, _urlFacture = string.Empty;
    private string _erreurEmailFacture = string.Empty, _erreurNiuFacture = string.Empty, _erreurRccmFacture = string.Empty, _erreurMentionLegaleFacture = string.Empty, _erreurUrlFacture = string.Empty;

    // --- Carte règles ---
    private string _delaiStandardTexte = string.Empty;
    private string _delaiUrgenceTexte = string.Empty;
    private string _supplementUrgenceTexte = string.Empty;
    private string _seuilPointsTexte = string.Empty;
    private string _remiseFideliteTexte = string.Empty;
    private string _joursAbandonTexte = string.Empty;
    private string _erreurDelaiStandard = string.Empty;
    private string _erreurDelaiUrgence = string.Empty;
    private string _erreurSupplementUrgence = string.Empty;
    private string _erreurSeuilPoints = string.Empty;
    private string _erreurRemiseFidelite = string.Empty;
    private string _erreurJoursAbandon = string.Empty;
    private string _rappelApres = "2", _rappelIntervalle = "3", _rappelMax = "3";
    private string _modeleMessageRecu = string.Empty, _modeleMessageRappel = string.Empty, _modeleMessagePret = string.Empty;
    private string _erreurRappelApres = string.Empty, _erreurRappelIntervalle = string.Empty, _erreurRappelMax = string.Empty;
    private string _erreurModeleRecu = string.Empty, _erreurModeleRappel = string.Empty, _erreurModelePret = string.Empty;

    // --- Carte serveur ---
    private string _hoteAffiche = string.Empty;
    private string _portAffiche = string.Empty;
    private string _baseAffichee = string.Empty;
    private bool _serveurConnecte;
    private bool _testServeurEnCours;
    private string _statutServeur = "Vérification…";

    // --- Carte sauvegarde et états d'attente ---
    private bool _sauvegardeEnCours;
    private bool _enregistrementIdentiteEnCours;
    private bool _enregistrementReglesEnCours;
    private bool _donneesDemoEnCours;
    private string _versionSchemaBase = "Lecture en cours…";

    public ParametresViewModel()
        : this(App.Parametres, App.Auth, App.Config, App.Connexions, App.DonneesDemo)
    {
    }

    public ParametresViewModel(
        IParametresService parametresService,
        AuthService auth,
        ConfigService configService,
        DbConnectionFactory fabrique,
        DonneesDemoService? donneesDemoService = null,
        Func<Task<string>>? lireVersionSchema = null)
    {
        _parametresService = parametresService ?? throw new ArgumentNullException(nameof(parametresService));
        _auth = auth ?? throw new ArgumentNullException(nameof(auth));
        _configService = configService ?? throw new ArgumentNullException(nameof(configService));
        _fabrique = fabrique ?? throw new ArgumentNullException(nameof(fabrique));
        _sauvegardeService = new SauvegardeService(_configService);
        _donneesDemoService = donneesDemoService ?? new DonneesDemoService(_fabrique, () => _auth.PeutAcceder(Ecrans.Parametres));
        _lireVersionSchema = lireVersionSchema ?? LireVersionSchemaAsync;

        EnregistrerIdentiteCommand = new RelayCommand(() => _ = EnregistrerIdentiteAsync(), () => !EnregistrementIdentiteEnCours);
        AnnulerIdentiteCommand = new RelayCommand(ChargerIdentite, () => !EnregistrementIdentiteEnCours);
        EnregistrerReglesCommand = new RelayCommand(() => _ = EnregistrerReglesAsync(), () => !EnregistrementReglesEnCours);
        AnnulerReglesCommand = new RelayCommand(ChargerRegles, () => !EnregistrementReglesEnCours);
        TesterConnexionCommand = new RelayCommand(() => _ = TesterConnexionAsync(), () => !TestServeurEnCours);
        ConfigurerServeurCommand = new RelayCommand(ConfigurerServeur, () => !TestServeurEnCours);
        SauvegarderCommand = new RelayCommand(() => _ = SauvegarderAsync(), () => !SauvegardeEnCours);
#if DEBUG
        OuvrirGalerieCommand = new RelayCommand(OuvrirGalerie);
#else
        OuvrirGalerieCommand = new RelayCommand(() => { });
#endif
        ChargerDonneesDemoCommand = new RelayCommand(async () => await GererDonneesDemoAsync(charger: true), () => EstAdmin && !DonneesDemoEnCours);
        SupprimerDonneesDemoCommand = new RelayCommand(async () => await GererDonneesDemoAsync(charger: false), () => EstAdmin && !DonneesDemoEnCours);
        EnregistrerWhatsAppCommand = new RelayCommand(async () => await EnregistrerWhatsAppAsync(), () => EstAdmin);
        BasculerAffichageJetonCommand = new RelayCommand(() => AfficherJetonWhatsApp=!AfficherJetonWhatsApp);
        TesterWhatsAppCommand = new RelayCommand(async () => await TesterWhatsAppAsync(), () => EstAdmin && !_testWhatsAppEnCours);

        ChargerIdentite();
        ChargerRegles();
        ChargerWhatsApp();
        ChargerInfoServeur();
        _ = ActualiserVersionSchemaAsync();
    }

    // ==================== COMMANDES ====================

    public RelayCommand EnregistrerIdentiteCommand { get; }
    public RelayCommand AnnulerIdentiteCommand { get; }
    public RelayCommand EnregistrerReglesCommand { get; }
    public RelayCommand AnnulerReglesCommand { get; }
    public RelayCommand TesterConnexionCommand { get; }
    public RelayCommand ConfigurerServeurCommand { get; }
    public RelayCommand SauvegarderCommand { get; }
    public RelayCommand OuvrirGalerieCommand { get; }
    public RelayCommand ChargerDonneesDemoCommand { get; }
    public RelayCommand SupprimerDonneesDemoCommand { get; }
    public RelayCommand EnregistrerWhatsAppCommand { get; }
    public RelayCommand BasculerAffichageJetonCommand { get; }
    public RelayCommand TesterWhatsAppCommand { get; }
    public string NumeroTestWhatsApp { get=>_numeroTestWhatsApp; set=>SetProperty(ref _numeroTestWhatsApp,value); }
    public bool TestWhatsAppEnCours { get=>_testWhatsAppEnCours; private set { if(SetProperty(ref _testWhatsAppEnCours,value))TesterWhatsAppCommand.RaiseCanExecuteChanged(); } }
    public ConfigurationWhatsApp ConfigurationWhatsApp { get=>_configurationWhatsApp; private set=>SetProperty(ref _configurationWhatsApp,value); }
    public bool AfficherJetonWhatsApp { get=>_afficherJetonWhatsApp; set=>SetProperty(ref _afficherJetonWhatsApp,value); }
    public string MessageWhatsApp { get=>_messageWhatsApp; private set=>SetProperty(ref _messageWhatsApp,value); }
    public string ModeWhatsApp { get=>ConfigurationWhatsApp.Mode.ToString(); set { if(Enum.TryParse<ModeWhatsApp>(value,true,out var m)){ConfigurationWhatsApp=ConfigurationWhatsApp with{Mode=m};OnPropertyChanged(nameof(ModeWhatsApp));} } }
    public string IdNumeroWhatsApp { get=>ConfigurationWhatsApp.IdNumero; set=>ConfigurationWhatsApp=ConfigurationWhatsApp with{IdNumero=value??string.Empty}; }
    public string JetonWhatsApp { get=>ConfigurationWhatsApp.Jeton; set=>ConfigurationWhatsApp=ConfigurationWhatsApp with{Jeton=value??string.Empty}; }
    public string VersionApiWhatsApp { get=>ConfigurationWhatsApp.VersionApi; set=>ConfigurationWhatsApp=ConfigurationWhatsApp with{VersionApi=value??string.Empty}; }
    public string ModeleRecuWhatsApp { get=>ConfigurationWhatsApp.ModeleRecu; set=>ConfigurationWhatsApp=ConfigurationWhatsApp with{ModeleRecu=value??string.Empty}; }
    public string ModeleRappelWhatsApp { get=>ConfigurationWhatsApp.ModeleRappel; set=>ConfigurationWhatsApp=ConfigurationWhatsApp with{ModeleRappel=value??string.Empty}; }
    public string ModelePretWhatsApp { get=>ConfigurationWhatsApp.ModelePret; set=>ConfigurationWhatsApp=ConfigurationWhatsApp with{ModelePret=value??string.Empty}; }
    public string LangueWhatsApp { get=>ConfigurationWhatsApp.Langue; set=>ConfigurationWhatsApp=ConfigurationWhatsApp with{Langue=value??string.Empty}; }
    public string ErreurIdNumeroWhatsApp => ConfigurationWhatsApp.Valider().GetValueOrDefault(nameof(ConfigurationWhatsApp.IdNumero),string.Empty);
    public string ErreurJetonWhatsApp => ConfigurationWhatsApp.Valider().GetValueOrDefault(nameof(ConfigurationWhatsApp.Jeton),string.Empty);
    public string ErreurVersionApiWhatsApp => ConfigurationWhatsApp.Valider().GetValueOrDefault(nameof(ConfigurationWhatsApp.VersionApi),string.Empty);
    public string ErreurModeleRecuWhatsApp => ConfigurationWhatsApp.Valider().GetValueOrDefault(nameof(ConfigurationWhatsApp.ModeleRecu),string.Empty);
    public string ErreurModeleRappelWhatsApp => ConfigurationWhatsApp.Valider().GetValueOrDefault(nameof(ConfigurationWhatsApp.ModeleRappel),string.Empty);
    public string ErreurModelePretWhatsApp => ConfigurationWhatsApp.Valider().GetValueOrDefault(nameof(ConfigurationWhatsApp.ModelePret),string.Empty);
    public string ErreurLangueWhatsApp => ConfigurationWhatsApp.Valider().GetValueOrDefault(nameof(ConfigurationWhatsApp.Langue),string.Empty);
    public bool EstDebug => ModeCompilation.EstDebug;
    public bool EstAdmin => _auth.PeutAcceder(Ecrans.Parametres);
    public bool DonneesDemoEnCours
    {
        get => _donneesDemoEnCours;
        private set
        {
            if (SetProperty(ref _donneesDemoEnCours, value))
            {
                ChargerDonneesDemoCommand.RaiseCanExecuteChanged();
                SupprimerDonneesDemoCommand.RaiseCanExecuteChanged();
            }
        }
    }
    public string VersionApplication => Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0";
    public int AnneeApplication => DateTime.Now.Year;
    public string VersionSchemaBase { get => _versionSchemaBase; private set => SetProperty(ref _versionSchemaBase, value); }

    // ==================== PROPRIÉTÉS IDENTITÉ ====================

    public string NomPressing
    {
        get => _nomPressing;
        set { if (SetProperty(ref _nomPressing, value)) ErreurNomPressing = string.Empty; }
    }

    public string Adresse
    {
        get => _adresse;
        set { if (SetProperty(ref _adresse, value)) ErreurAdresse = string.Empty; }
    }

    public string Telephone
    {
        get => _telephone;
        set { if (SetProperty(ref _telephone, value)) ErreurTelephone = string.Empty; }
    }

    public string Devise
    {
        get => _devise;
        set { if (SetProperty(ref _devise, value)) ErreurDevise = string.Empty; }
    }

    public string ErreurNomPressing { get => _erreurNomPressing; set => SetProperty(ref _erreurNomPressing, value); }
    public string ErreurAdresse { get => _erreurAdresse; set => SetProperty(ref _erreurAdresse, value); }
    public string ErreurTelephone { get => _erreurTelephone; set => SetProperty(ref _erreurTelephone, value); }
    public string ErreurDevise { get => _erreurDevise; set => SetProperty(ref _erreurDevise, value); }
    public string EmailFacture { get => _emailFacture; set => SetProperty(ref _emailFacture, value); }
    public string NiuFacture { get => _niuFacture; set => SetProperty(ref _niuFacture, value); }
    public string RccmFacture { get => _rccmFacture; set => SetProperty(ref _rccmFacture, value); }
    public string MentionLegaleFacture { get => _mentionLegaleFacture; set => SetProperty(ref _mentionLegaleFacture, value); }
    public string UrlFacture { get => _urlFacture; set => SetProperty(ref _urlFacture, value); }
    public string ErreurEmailFacture { get => _erreurEmailFacture; set => SetProperty(ref _erreurEmailFacture, value); }
    public string ErreurNiuFacture { get => _erreurNiuFacture; set => SetProperty(ref _erreurNiuFacture, value); }
    public string ErreurRccmFacture { get => _erreurRccmFacture; set => SetProperty(ref _erreurRccmFacture, value); }
    public string ErreurMentionLegaleFacture { get => _erreurMentionLegaleFacture; set => SetProperty(ref _erreurMentionLegaleFacture, value); }
    public string ErreurUrlFacture { get => _erreurUrlFacture; set => SetProperty(ref _erreurUrlFacture, value); }

    // ==================== PROPRIÉTÉS RÈGLES ====================

    public string DelaiStandardTexte
    {
        get => _delaiStandardTexte;
        set { if (SetProperty(ref _delaiStandardTexte, value)) ErreurDelaiStandard = string.Empty; }
    }

    public string DelaiUrgenceTexte
    {
        get => _delaiUrgenceTexte;
        set { if (SetProperty(ref _delaiUrgenceTexte, value)) ErreurDelaiUrgence = string.Empty; }
    }

    public string SupplementUrgenceTexte
    {
        get => _supplementUrgenceTexte;
        set { if (SetProperty(ref _supplementUrgenceTexte, value)) ErreurSupplementUrgence = string.Empty; }
    }

    public string SeuilPointsTexte
    {
        get => _seuilPointsTexte;
        set { if (SetProperty(ref _seuilPointsTexte, value)) ErreurSeuilPoints = string.Empty; }
    }

    public string RemiseFideliteTexte
    {
        get => _remiseFideliteTexte;
        set { if (SetProperty(ref _remiseFideliteTexte, value)) ErreurRemiseFidelite = string.Empty; }
    }

    public string JoursAbandonTexte
    {
        get => _joursAbandonTexte;
        set { if (SetProperty(ref _joursAbandonTexte, value)) ErreurJoursAbandon = string.Empty; }
    }

    public string ErreurDelaiStandard { get => _erreurDelaiStandard; set => SetProperty(ref _erreurDelaiStandard, value); }
    public string ErreurDelaiUrgence { get => _erreurDelaiUrgence; set => SetProperty(ref _erreurDelaiUrgence, value); }
    public string ErreurSupplementUrgence { get => _erreurSupplementUrgence; set => SetProperty(ref _erreurSupplementUrgence, value); }
    public string ErreurSeuilPoints { get => _erreurSeuilPoints; set => SetProperty(ref _erreurSeuilPoints, value); }
    public string ErreurRemiseFidelite { get => _erreurRemiseFidelite; set => SetProperty(ref _erreurRemiseFidelite, value); }
    public string ErreurJoursAbandon { get => _erreurJoursAbandon; set => SetProperty(ref _erreurJoursAbandon, value); }
    public string RappelApres { get=>_rappelApres; set=>SetProperty(ref _rappelApres,value); }
    public string RappelIntervalle { get=>_rappelIntervalle; set=>SetProperty(ref _rappelIntervalle,value); }
    public string RappelMax { get=>_rappelMax; set=>SetProperty(ref _rappelMax,value); }
    public string ModeleMessageRecu { get=>_modeleMessageRecu; set=>SetProperty(ref _modeleMessageRecu,value); }
    public string ModeleMessageRappel { get=>_modeleMessageRappel; set=>SetProperty(ref _modeleMessageRappel,value); }
    public string ModeleMessagePret { get=>_modeleMessagePret; set=>SetProperty(ref _modeleMessagePret,value); }
    public string ErreurRappelApres { get=>_erreurRappelApres; private set=>SetProperty(ref _erreurRappelApres,value); }
    public string ErreurRappelIntervalle { get=>_erreurRappelIntervalle; private set=>SetProperty(ref _erreurRappelIntervalle,value); }
    public string ErreurRappelMax { get=>_erreurRappelMax; private set=>SetProperty(ref _erreurRappelMax,value); }
    public string ErreurModeleRecu { get=>_erreurModeleRecu; private set=>SetProperty(ref _erreurModeleRecu,value); }
    public string ErreurModeleRappel { get=>_erreurModeleRappel; private set=>SetProperty(ref _erreurModeleRappel,value); }
    public string ErreurModelePret { get=>_erreurModelePret; private set=>SetProperty(ref _erreurModelePret,value); }

    // ==================== PROPRIÉTÉS SERVEUR ====================

    public string HoteAffiche { get => _hoteAffiche; set => SetProperty(ref _hoteAffiche, value); }
    public string PortAffiche { get => _portAffiche; set => SetProperty(ref _portAffiche, value); }
    public string BaseAffichee { get => _baseAffichee; set => SetProperty(ref _baseAffichee, value); }

    public bool ServeurConnecte
    {
        get => _serveurConnecte;
        set => SetProperty(ref _serveurConnecte, value);
    }

    public bool TestServeurEnCours
    {
        get => _testServeurEnCours;
        set
        {
            if (SetProperty(ref _testServeurEnCours, value))
            {
                TesterConnexionCommand.RaiseCanExecuteChanged();
                ConfigurerServeurCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string StatutServeur { get => _statutServeur; set => SetProperty(ref _statutServeur, value); }

    // ==================== PROPRIÉTÉS ÉTATS ====================

    public bool SauvegardeEnCours
    {
        get => _sauvegardeEnCours;
        set
        {
            if (SetProperty(ref _sauvegardeEnCours, value))
                SauvegarderCommand.RaiseCanExecuteChanged();
        }
    }

    public bool EnregistrementIdentiteEnCours
    {
        get => _enregistrementIdentiteEnCours;
        set
        {
            if (SetProperty(ref _enregistrementIdentiteEnCours, value))
            {
                EnregistrerIdentiteCommand.RaiseCanExecuteChanged();
                AnnulerIdentiteCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool EnregistrementReglesEnCours
    {
        get => _enregistrementReglesEnCours;
        set
        {
            if (SetProperty(ref _enregistrementReglesEnCours, value))
            {
                EnregistrerReglesCommand.RaiseCanExecuteChanged();
                AnnulerReglesCommand.RaiseCanExecuteChanged();
            }
        }
    }

    // ==================== CHARGEMENT PAR CARTE ====================

    private void ChargerIdentite()
    {
        var c = _parametresService.Courants;
        NomPressing = c.NomPressing;
        Adresse = c.Adresse;
        Telephone = c.Telephone;
        Devise = c.Devise;
        EmailFacture = c.Email; NiuFacture = c.Niu; RccmFacture = c.Rccm; MentionLegaleFacture = c.MentionLegale; UrlFacture = c.UrlFacture;
        EffacerErreursIdentite();
    }

    private void ChargerRegles()
    {
        var c = _parametresService.Courants;
        DelaiStandardTexte = c.DelaiStandardJours.ToString(CultureInfo.InvariantCulture);
        DelaiUrgenceTexte = c.DelaiUrgenceJours.ToString(CultureInfo.InvariantCulture);
        SupplementUrgenceTexte = c.SupplementUrgencePourcent.ToString(CultureInfo.InvariantCulture);
        SeuilPointsTexte = c.SeuilPointsRemise.ToString(CultureInfo.InvariantCulture);
        RemiseFideliteTexte = c.RemiseFidelitePourcent.ToString(CultureInfo.InvariantCulture);
        JoursAbandonTexte = c.JoursAbandon.ToString(CultureInfo.InvariantCulture);
        RappelApres=c.RappelApresJours.ToString(CultureInfo.InvariantCulture); RappelIntervalle=c.RappelIntervalleJours.ToString(CultureInfo.InvariantCulture); RappelMax=c.RappelMax.ToString(CultureInfo.InvariantCulture);
        ModeleMessageRecu=c.ModeleMessageRecu; ModeleMessageRappel=c.ModeleMessageRappel; ModeleMessagePret=c.ModeleMessagePret;
        EffacerErreursRegles();
    }

    private void ChargerWhatsApp()
    {
        ConfigurationWhatsApp=_configService.ObtenirWhatsApp();
        OnPropertyChanged(nameof(ModeWhatsApp));OnPropertyChanged(nameof(IdNumeroWhatsApp));OnPropertyChanged(nameof(JetonWhatsApp));
        OnPropertyChanged(nameof(VersionApiWhatsApp));OnPropertyChanged(nameof(ModeleRecuWhatsApp));OnPropertyChanged(nameof(ModeleRappelWhatsApp));OnPropertyChanged(nameof(ModelePretWhatsApp));OnPropertyChanged(nameof(LangueWhatsApp));
    }

    private async Task EnregistrerWhatsAppAsync()
    {
        if(!EstAdmin){MessageWhatsApp="Accès refusé.";return;}
        var erreurs=ConfigurationWhatsApp.Valider();
        foreach(var nom in new[]{nameof(ErreurIdNumeroWhatsApp),nameof(ErreurJetonWhatsApp),nameof(ErreurVersionApiWhatsApp),nameof(ErreurModeleRecuWhatsApp),nameof(ErreurModeleRappelWhatsApp),nameof(ErreurModelePretWhatsApp),nameof(ErreurLangueWhatsApp)})OnPropertyChanged(nom);
        if(erreurs.Count>0){MessageWhatsApp=string.Join(" ",erreurs.Values);return;}
        var resultat=await Task.Run(()=>_configService.EnregistrerWhatsApp(ConfigurationWhatsApp));
        MessageWhatsApp=resultat.Message;
    }

    private async Task TesterWhatsAppAsync()
    {
        if(!EstAdmin)return;
        TestWhatsAppEnCours=true;
        try
        {
            ResultatEnvoi resultat;
            if(ConfigurationWhatsApp.Mode==Laundrypress.App.Models.ModeWhatsApp.Api)
            {
                using var http=new HttpClient();
                resultat=await new Laundrypress.App.Services.Messagerie.WhatsAppApiService(http,ConfigurationWhatsApp).TesterAsync(NumeroTestWhatsApp);
            }
            else resultat=await new Laundrypress.App.Services.Messagerie.WhatsAppLienService().TesterAsync(NumeroTestWhatsApp);
            MessageWhatsApp=resultat.Message;
        }
        catch(Exception ex){Journal.Erreur("Test de configuration WhatsApp impossible",ex);MessageWhatsApp="Le test WhatsApp a échoué. Vérifiez les réglages.";}
        finally{TestWhatsAppEnCours=false;}
    }

    private void EffacerErreursIdentite()
    {
        ErreurNomPressing = string.Empty;
        ErreurAdresse = string.Empty;
        ErreurTelephone = string.Empty;
        ErreurDevise = string.Empty;
        ErreurEmailFacture = ErreurNiuFacture = ErreurRccmFacture = ErreurMentionLegaleFacture = ErreurUrlFacture = string.Empty;
    }

    private void EffacerErreursRegles()
    {
        ErreurDelaiStandard = string.Empty;
        ErreurDelaiUrgence = string.Empty;
        ErreurSupplementUrgence = string.Empty;
        ErreurSeuilPoints = string.Empty;
        ErreurRemiseFidelite = string.Empty;
        ErreurJoursAbandon = string.Empty;
        ErreurRappelApres=ErreurRappelIntervalle=ErreurRappelMax=ErreurModeleRecu=ErreurModeleRappel=ErreurModelePret=string.Empty;
    }

    // ==================== ENREGISTREMENT IDENTITÉ ====================

    private async Task EnregistrerIdentiteAsync()
    {
        if (!_auth.PeutAcceder(Ecrans.Parametres))
        {
            NotificationService.Erreur("Accès refusé");
            return;
        }

        // Chaque carte ne modifie que ses propres propriétés sur la base enregistrée
        var candidats = _parametresService.Courants.Copier();
        candidats.NomPressing = NomPressing ?? string.Empty;
        candidats.Adresse = Adresse ?? string.Empty;
        candidats.Telephone = Telephone ?? string.Empty;
        candidats.Devise = Devise ?? string.Empty;
        candidats.Email = EmailFacture ?? string.Empty; candidats.Niu = NiuFacture ?? string.Empty;
        candidats.Rccm = RccmFacture ?? string.Empty; candidats.MentionLegale = MentionLegaleFacture ?? string.Empty;
        candidats.UrlFacture = UrlFacture ?? string.Empty;

        var erreurs = candidats.Valider();
        EffacerErreursIdentite();

        ErreurNomPressing = erreurs.GetValueOrDefault(nameof(ParametresPressing.NomPressing), string.Empty);
        ErreurAdresse = erreurs.GetValueOrDefault(nameof(ParametresPressing.Adresse), string.Empty);
        ErreurTelephone = erreurs.GetValueOrDefault(nameof(ParametresPressing.Telephone), string.Empty);
        ErreurDevise = erreurs.GetValueOrDefault(nameof(ParametresPressing.Devise), string.Empty);
        ErreurEmailFacture = erreurs.GetValueOrDefault(nameof(ParametresPressing.Email), string.Empty);
        ErreurNiuFacture = erreurs.GetValueOrDefault(nameof(ParametresPressing.Niu), string.Empty);
        ErreurRccmFacture = erreurs.GetValueOrDefault(nameof(ParametresPressing.Rccm), string.Empty);
        ErreurMentionLegaleFacture = erreurs.GetValueOrDefault(nameof(ParametresPressing.MentionLegale), string.Empty);
        ErreurUrlFacture = erreurs.GetValueOrDefault(nameof(ParametresPressing.UrlFacture), string.Empty);

        if (!string.IsNullOrEmpty(ErreurNomPressing) ||
            !string.IsNullOrEmpty(ErreurAdresse) ||
            !string.IsNullOrEmpty(ErreurTelephone) ||
            !string.IsNullOrEmpty(ErreurDevise) || !string.IsNullOrEmpty(ErreurEmailFacture) || !string.IsNullOrEmpty(ErreurNiuFacture)
            || !string.IsNullOrEmpty(ErreurRccmFacture) || !string.IsNullOrEmpty(ErreurMentionLegaleFacture) || !string.IsNullOrEmpty(ErreurUrlFacture))
        {
            return;
        }

        EnregistrementIdentiteEnCours = true;
        try
        {
            var resultat = await _parametresService.EnregistrerAsync(candidats);
            if (resultat.Succes)
            {
                ChargerIdentite();
                NotificationService.Succes("Paramètres enregistrés");
            }
            else
            {
                NotificationService.Erreur(resultat.Message);
            }
        }
        finally
        {
            EnregistrementIdentiteEnCours = false;
        }
    }

    // ==================== ENREGISTREMENT RÈGLES ====================

    private static bool EssayerLireEntier(string? texte, out int valeur, out string messageErreur)
    {
        if (int.TryParse(texte?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out valeur))
        {
            messageErreur = string.Empty;
            return true;
        }

        valeur = 0;
        messageErreur = "Saisissez un nombre entier valide.";
        return false;
    }

    private async Task EnregistrerReglesAsync()
    {
        if (!_auth.PeutAcceder(Ecrans.Parametres))
        {
            NotificationService.Erreur("Accès refusé");
            return;
        }

        EffacerErreursRegles();

        var candidats = _parametresService.Courants.Copier();
        var erreurParsing = false;

        var standardOk = EssayerLireEntier(DelaiStandardTexte, out var delaiStandard, out var errStandard);
        if (standardOk) candidats.DelaiStandardJours = delaiStandard; else { ErreurDelaiStandard = errStandard; erreurParsing = true; }

        if (EssayerLireEntier(DelaiUrgenceTexte, out var delaiUrgence, out var errUrgence))
            candidats.DelaiUrgenceJours = delaiUrgence;
        else { ErreurDelaiUrgence = errUrgence; erreurParsing = true; }

        if (EssayerLireEntier(SupplementUrgenceTexte, out var supplement, out var errSupplement))
            candidats.SupplementUrgencePourcent = supplement;
        else { ErreurSupplementUrgence = errSupplement; erreurParsing = true; }

        if (EssayerLireEntier(SeuilPointsTexte, out var seuil, out var errSeuil))
            candidats.SeuilPointsRemise = seuil;
        else { ErreurSeuilPoints = errSeuil; erreurParsing = true; }

        if (EssayerLireEntier(RemiseFideliteTexte, out var remise, out var errRemise))
            candidats.RemiseFidelitePourcent = remise;
        else { ErreurRemiseFidelite = errRemise; erreurParsing = true; }

        if (EssayerLireEntier(JoursAbandonTexte, out var abandon, out var errAbandon))
            candidats.JoursAbandon = abandon;
        else { ErreurJoursAbandon = errAbandon; erreurParsing = true; }

        if(EssayerLireEntier(RappelApres,out var rappApres,out var errRap))candidats.RappelApresJours=rappApres;else{ErreurRappelApres=errRap;erreurParsing=true;}
        if(EssayerLireEntier(RappelIntervalle,out var rappIntervalle,out var errInt))candidats.RappelIntervalleJours=rappIntervalle;else{ErreurRappelIntervalle=errInt;erreurParsing=true;}
        if(EssayerLireEntier(RappelMax,out var rappMax,out var errMax))candidats.RappelMax=rappMax;else{ErreurRappelMax=errMax;erreurParsing=true;}
        candidats.ModeleMessageRecu=ModeleMessageRecu; candidats.ModeleMessageRappel=ModeleMessageRappel; candidats.ModeleMessagePret=ModeleMessagePret;

        var erreurs = candidats.Valider();

        if (string.IsNullOrEmpty(ErreurDelaiStandard))
            ErreurDelaiStandard = erreurs.GetValueOrDefault(nameof(ParametresPressing.DelaiStandardJours), string.Empty);

        // On n'affiche pas d'erreur comparative sur le délai d'urgence si le standard est illisible
        if (string.IsNullOrEmpty(ErreurDelaiUrgence) && standardOk)
            ErreurDelaiUrgence = erreurs.GetValueOrDefault(nameof(ParametresPressing.DelaiUrgenceJours), string.Empty);

        if (string.IsNullOrEmpty(ErreurSupplementUrgence))
            ErreurSupplementUrgence = erreurs.GetValueOrDefault(nameof(ParametresPressing.SupplementUrgencePourcent), string.Empty);

        if (string.IsNullOrEmpty(ErreurSeuilPoints))
            ErreurSeuilPoints = erreurs.GetValueOrDefault(nameof(ParametresPressing.SeuilPointsRemise), string.Empty);

        if (string.IsNullOrEmpty(ErreurRemiseFidelite))
            ErreurRemiseFidelite = erreurs.GetValueOrDefault(nameof(ParametresPressing.RemiseFidelitePourcent), string.Empty);

        if (string.IsNullOrEmpty(ErreurJoursAbandon))
            ErreurJoursAbandon = erreurs.GetValueOrDefault(nameof(ParametresPressing.JoursAbandon), string.Empty);
        ErreurRappelApres=erreurs.GetValueOrDefault(nameof(ParametresPressing.RappelApresJours),ErreurRappelApres);
        ErreurRappelIntervalle=erreurs.GetValueOrDefault(nameof(ParametresPressing.RappelIntervalleJours),ErreurRappelIntervalle);
        ErreurRappelMax=erreurs.GetValueOrDefault(nameof(ParametresPressing.RappelMax),ErreurRappelMax);
        ErreurModeleRecu=erreurs.GetValueOrDefault(nameof(ParametresPressing.ModeleMessageRecu),string.Empty);
        ErreurModeleRappel=erreurs.GetValueOrDefault(nameof(ParametresPressing.ModeleMessageRappel),string.Empty);
        ErreurModelePret=erreurs.GetValueOrDefault(nameof(ParametresPressing.ModeleMessagePret),string.Empty);

        if (erreurParsing ||
            !string.IsNullOrEmpty(ErreurDelaiStandard) ||
            !string.IsNullOrEmpty(ErreurDelaiUrgence) ||
            !string.IsNullOrEmpty(ErreurSupplementUrgence) ||
            !string.IsNullOrEmpty(ErreurSeuilPoints) ||
            !string.IsNullOrEmpty(ErreurRemiseFidelite) ||
            !string.IsNullOrEmpty(ErreurJoursAbandon) || !string.IsNullOrEmpty(ErreurRappelApres) || !string.IsNullOrEmpty(ErreurRappelIntervalle) || !string.IsNullOrEmpty(ErreurRappelMax) || !string.IsNullOrEmpty(ErreurModeleRecu) || !string.IsNullOrEmpty(ErreurModeleRappel) || !string.IsNullOrEmpty(ErreurModelePret))
        {
            return;
        }

        EnregistrementReglesEnCours = true;
        try
        {
            var resultat = await _parametresService.EnregistrerAsync(candidats);
            if (resultat.Succes)
            {
                ChargerRegles();
                NotificationService.Succes("Paramètres enregistrés");
            }
            else
            {
                NotificationService.Erreur(resultat.Message);
            }
        }
        finally
        {
            EnregistrementReglesEnCours = false;
        }
    }

    // ==================== SERVEUR ET SAUVEGARDE ====================

    private void ChargerInfoServeur()
    {
        var p = _configService.Obtenir();
        HoteAffiche = p.Hote;
        PortAffiche = p.Port.ToString(CultureInfo.InvariantCulture);
        BaseAffichee = p.Base;

        _ = TesterConnexionAsync();
    }

    private async Task TesterConnexionAsync()
    {
        TestServeurEnCours = true;
        StatutServeur = "Vérification…";
        try
        {
            var resultat = await _fabrique.TesterAsync();
            ServeurConnecte = resultat.Succes;
            StatutServeur = resultat.Succes ? "Connecté" : "Injoignable";
        }
        catch
        {
            ServeurConnecte = false;
            StatutServeur = "Injoignable";
        }
        finally
        {
            TestServeurEnCours = false;
        }
    }

    private void ConfigurerServeur()
    {
        var fenetre = new ConnexionBaseWindow();
        var principale = Application.Current?.MainWindow;
        if (principale is not null && principale.IsVisible)
        {
            fenetre.Owner = principale;
            fenetre.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }

        if (fenetre.ShowDialog() == true)
        {
            // Recharge les informations serveur et relance le test après enregistrement
            ChargerInfoServeur();
        }
    }

    private async Task SauvegarderAsync()
    {
        // Nom proposé avec la date et l'heure pour identifier facilement la sauvegarde
        var nomPropose = $"laundrypress_{DateTime.Now:yyyyMMdd_HHmm}.backup";

        var dialogue = new SaveFileDialog
        {
            Title = "Sauvegarder la base de données",
            FileName = nomPropose,
            DefaultExt = ".backup",
            Filter = "Sauvegarde PostgreSQL (*.backup)|*.backup|Tous les fichiers (*.*)|*.*"
        };

        if (dialogue.ShowDialog() != true)
            return;

        SauvegardeEnCours = true;
        try
        {
            var resultat = await _sauvegardeService.SauvegarderAsync(dialogue.FileName);
            if (resultat.Succes)
                NotificationService.Succes(resultat.Message);
            else
                NotificationService.Erreur(resultat.Message);
        }
        finally
        {
            SauvegardeEnCours = false;
        }
    }

#if DEBUG
    private static void OuvrirGalerie()
    {
        var galerie = new GalerieWindow();
        var principale = Application.Current?.MainWindow;
        if (principale is not null && principale.IsVisible)
            galerie.Owner = principale;

        galerie.Show();
    }
#endif

    private async Task ActualiserVersionSchemaAsync()
    {
        try { VersionSchemaBase = await _lireVersionSchema(); }
        catch { VersionSchemaBase = "Indisponible"; }
    }

    private async Task<string> LireVersionSchemaAsync()
    {
        try
        {
            return await Task.Run(async () =>
            {
                await using var connexion = _fabrique.Creer();
                await connexion.OpenAsync();
                var version = await connexion.ExecuteScalarAsync<int?>("SELECT MAX(version) FROM schema_version");
                return version?.ToString(CultureInfo.InvariantCulture) ?? "Indisponible";
            });
        }
        catch
        {
            // La carte À propos reste lisible même si la base n'est pas joignable.
            return "Indisponible";
        }
    }

    private async Task GererDonneesDemoAsync(bool charger)
    {
        if (!EstAdmin || DonneesDemoEnCours) return;
        var question = charger
            ? "Ajouter des clients et commandes d'exemple pour une présentation ?"
            : "Supprimer les données de démonstration repérées dans la base ?";
        if (!MessageService.Confirmer(question, "Mode démonstration")) return;

        DonneesDemoEnCours = true;
        try
        {
            var resultat = charger
                ? await _donneesDemoService.ChargerAsync()
                : await _donneesDemoService.SupprimerAsync();
            if (!resultat.Succes)
            {
                NotificationService.Erreur(resultat.Message);
                return;
            }
            NotificationService.Succes($"{resultat.Message} {resultat.Clients} clients, {resultat.Commandes} commandes.");
        }
        catch (Exception ex)
        {
            Journal.Erreur("Opération sur les données de démonstration impossible", ex);
            NotificationService.Erreur("Impossible de terminer cette opération. Vérifiez la connexion à la base.");
        }
        finally { DonneesDemoEnCours = false; }
    }
}
