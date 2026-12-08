using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Services;

namespace Laundrypress.App.ViewModels;

/// <summary>
/// ViewModel d'une cellule de la grille des prix (couple TypeVetement / Service).
/// Assure le formatage ("1 500" / "—"), le suivi de modification et l'annulation locale.
/// </summary>
public class CelluleGrilleViewModel : ViewModelBase
{
    private readonly GrillePrix _grille;
    private readonly Action _surChangement;
    private string _texteSaisie = string.Empty;
    private string _texteAvantEdition = string.Empty;

    public CelluleGrilleViewModel(
        int typeVetementId,
        int serviceId,
        bool serviceActif,
        GrillePrix grille,
        Action surChangement)
    {
        TypeVetementId = typeVetementId;
        ServiceId = serviceId;
        ServiceActif = serviceActif;
        _grille = grille;
        _surChangement = surChangement;

        SynchroniserTexteDepuisGrille();
    }

    public int TypeVetementId { get; }
    public int ServiceId { get; }
    public bool ServiceActif { get; }

    /// <summary>
    /// Texte lié au TextBox en cours d'édition.
    /// </summary>
    public string TexteSaisie
    {
        get => _texteSaisie;
        set
        {
            if (_texteSaisie == value)
                return;

            _texteSaisie = value;
            _grille.DefinirTexte(TypeVetementId, ServiceId, value);
            OnPropertyChanged();
            NotifierEtat();
            _surChangement();
        }
    }

    /// <summary>
    /// Texte affiché hors édition : montant formaté avec espace insécable,
    /// "—" si vide, ou le texte saisi en rouge s'il contient une erreur.
    /// </summary>
    public string TexteAffiche
    {
        get
        {
            if (AUneErreur)
                return _texteSaisie;

            var valeur = _grille.ObtenirValeur(TypeVetementId, ServiceId);
            return valeur.HasValue
                ? MonnaieHelper.FormaterNombre(valeur.Value)
                : "—";
        }
    }

    public bool EstVide => !AUneErreur && !_grille.ObtenirValeur(TypeVetementId, ServiceId).HasValue;

    public bool EstModifiee => _grille.EstModifiee(TypeVetementId, ServiceId);

    public bool AUneErreur => _grille.EstEnErreur(TypeVetementId, ServiceId);

    public string MessageErreur => _grille.ObtenirErreurCellule(TypeVetementId, ServiceId) ?? string.Empty;

    /// <summary>
    /// Prépare la saisie brute (sans espace insécable) avant ouverture du TextBox
    /// et mémorise l'état antérieur pour pouvoir l'annuler avec Échap.
    /// </summary>
    public void DebuterEdition()
    {
        if (!AUneErreur)
        {
            var valeur = _grille.ObtenirValeur(TypeVetementId, ServiceId);
            _texteSaisie = valeur.HasValue
                ? valeur.Value.ToString("0", CultureInfo.InvariantCulture)
                : string.Empty;
            OnPropertyChanged(nameof(TexteSaisie));
        }

        _texteAvantEdition = _texteSaisie;
    }

    /// <summary>
    /// Rétablit la valeur d'avant l'entrée dans la cellule (touche Échap).
    /// </summary>
    public void AnnulerEdition()
    {
        TexteSaisie = _texteAvantEdition;
        TerminerEdition();
    }

    /// <summary>
    /// Reformate proprement le texte après validation de la cellule.
    /// </summary>
    public void TerminerEdition()
    {
        if (!AUneErreur)
            SynchroniserTexteDepuisGrille();

        NotifierEtat();
    }

    /// <summary>
    /// Réaligne la cellule après Annuler() ou ValiderEnregistrement() global.
    /// </summary>
    public void RafraichirDepuisGrille()
    {
        SynchroniserTexteDepuisGrille();
        NotifierEtat();
    }

    private void SynchroniserTexteDepuisGrille()
    {
        var valeur = _grille.ObtenirValeur(TypeVetementId, ServiceId);
        _texteSaisie = valeur.HasValue
            ? valeur.Value.ToString("0", CultureInfo.InvariantCulture)
            : string.Empty;
        OnPropertyChanged(nameof(TexteSaisie));
    }

    private void NotifierEtat()
    {
        OnPropertyChanged(nameof(TexteAffiche));
        OnPropertyChanged(nameof(EstVide));
        OnPropertyChanged(nameof(EstModifiee));
        OnPropertyChanged(nameof(AUneErreur));
        OnPropertyChanged(nameof(MessageErreur));
    }
}

/// <summary>
/// Ligne de la grille des prix correspondant à un type de vêtement.
/// </summary>
public class LigneGrillePrixViewModel
{
    public LigneGrillePrixViewModel(TypeVetement typeVetement)
    {
        TypeVetementId = typeVetement.Id;
        NomTypeVetement = typeVetement.Nom;
    }

    public int TypeVetementId { get; }
    public string NomTypeVetement { get; }
    public Dictionary<int, CelluleGrilleViewModel> Cellules { get; } = [];
}

/// <summary>
/// Élément visuel pour la liste des services (affiche une description abrégée).
/// </summary>
public class ServiceElementViewModel
{
    public ServiceElementViewModel(Service service)
    {
        Service = service;
    }

    public Service Service { get; }
    public int Id => Service.Id;
    public string Nom => Service.Nom;
    public string Description => Service.Description ?? string.Empty;
    public bool ADonneesDescription => !string.IsNullOrWhiteSpace(Service.Description);
    public bool Actif => Service.Actif;
    public string LibelleStatut => Actif ? "Actif" : "Désactivé";
}

/// <summary>
/// ViewModel de l'écran Tarifs et services (M5).
/// </summary>
public class TarifsViewModel : ViewModelBase, IDisposable
{
    private readonly TarifService _tarifService;
    private readonly Func<bool> _peutAcceder;
    private readonly IParametresService _parametresService;
    private readonly GrillePrix _grille = new();

    private bool _estChargement;
    private string _erreurChargement = string.Empty;

    // --- Onglet Services ---
    private ServiceElementViewModel? _serviceSelectionne;
    private string _nomService = string.Empty;
    private string _descriptionService = string.Empty;
    private bool _serviceActif = true;
    private string _erreurNomService = string.Empty;
    private string _erreurDescriptionService = string.Empty;
    private string _erreurFormulaireService = string.Empty;
    private bool _enregistrementServiceEnCours;

    // --- Onglet Types de vêtements ---
    private TypeVetement? _typeSelectionne;
    private string _nomTypeVetement = string.Empty;
    private string _erreurNomType = string.Empty;
    private string _erreurFormulaireType = string.Empty;
    private bool _enregistrementTypeEnCours;

    // --- Onglet Grille ---
    private bool _enregistrementGrilleEnCours;

    public TarifsViewModel()
        : this(App.Tarifs, () => App.Auth.PeutAcceder(Ecrans.Tarifs), App.Parametres)
    {
    }

    public TarifsViewModel(
        TarifService tarifService,
        Func<bool> peutAcceder,
        IParametresService parametresService)
    {
        _tarifService = tarifService ?? throw new ArgumentNullException(nameof(tarifService));
        _peutAcceder = peutAcceder ?? throw new ArgumentNullException(nameof(peutAcceder));
        _parametresService = parametresService ?? throw new ArgumentNullException(nameof(parametresService));

        _parametresService.ParametresChanges += OnParametresChanges;

        RechargerCommand = new RelayCommand(() => _ = ChargerDonneesAsync());
        NouveauServiceCommand = new RelayCommand(NouveauService, () => !EnregistrementServiceEnCours);
        EnregistrerServiceCommand = new RelayCommand(() => _ = EnregistrerServiceAsync(), () => !EnregistrementServiceEnCours);

        AjouterTypeCommand = new RelayCommand(() => _ = AjouterTypeAsync(), () => !EnregistrementTypeEnCours);
        RenommerTypeCommand = new RelayCommand(() => _ = RenommerTypeAsync(), () => TypeSelectionne is not null && !EnregistrementTypeEnCours);

        EnregistrerGrilleCommand = new RelayCommand(() => _ = EnregistrerGrilleAsync(), () => PeutEnregistrerGrille);
        AnnulerGrilleCommand = new RelayCommand(AnnulerGrille, () => PeutAnnulerGrille);

        _ = ChargerDonneesAsync();
    }

    public event EventHandler? GrilleReconstruite;
    public event EventHandler? ValidationEditionDemandee;
    public event EventHandler? AnnulationEditionDemandee;
    public event EventHandler? FocusNomServiceDemande;

    // ==================== COLLECTIONS ====================

    public ObservableCollection<ServiceElementViewModel> Services { get; } = [];
    public ObservableCollection<TypeVetement> TypesVetement { get; } = [];
    public ObservableCollection<LigneGrillePrixViewModel> LignesGrille { get; } = [];

    public List<Service> ServicesPourGrille { get; private set; } = [];

    // ==================== COMMANDES ====================

    public RelayCommand RechargerCommand { get; }
    public RelayCommand NouveauServiceCommand { get; }
    public RelayCommand EnregistrerServiceCommand { get; }
    public RelayCommand AjouterTypeCommand { get; }
    public RelayCommand RenommerTypeCommand { get; }
    public RelayCommand EnregistrerGrilleCommand { get; }
    public RelayCommand AnnulerGrilleCommand { get; }

    // ==================== CHARGEMENT ET DEVISE ====================

    public bool EstChargement
    {
        get => _estChargement;
        set => SetProperty(ref _estChargement, value);
    }

    public string ErreurChargement
    {
        get => _erreurChargement;
        set
        {
            if (SetProperty(ref _erreurChargement, value))
                OnPropertyChanged(nameof(AErreurChargement));
        }
    }

    public bool AErreurChargement => !string.IsNullOrWhiteSpace(ErreurChargement);

    public string Devise => _parametresService.Courants.Devise;

    public string LegendeGrille =>
        $"Montants en {Devise} · « — » indique un service non proposé pour ce vêtement · Entrée valide et passe à la ligne suivante · Échap annule la saisie.";

    // ==================== PROPRIÉTÉS ONGLET SERVICES ====================

    public bool ListeServicesVide => !EstChargement && !AErreurChargement && Services.Count == 0;

    public ServiceElementViewModel? ServiceSelectionne
    {
        get => _serviceSelectionne;
        set
        {
            if (SetProperty(ref _serviceSelectionne, value))
            {
                RemplirFormulaireService(value?.Service);
                OnPropertyChanged(nameof(TitreFormulaireService));
                OnPropertyChanged(nameof(PeutModifierEtatService));
            }
        }
    }

    public string TitreFormulaireService =>
        ServiceSelectionne is null ? "Nouveau service" : "Modifier le service";

    // Un nouveau service est toujours créé actif ; on modifie l'état uniquement sur un service existant
    public bool PeutModifierEtatService => ServiceSelectionne is not null;

    public string NomService
    {
        get => _nomService;
        set
        {
            if (SetProperty(ref _nomService, value))
            {
                ErreurNomService = string.Empty;
                ErreurFormulaireService = string.Empty;
            }
        }
    }

    public string DescriptionService
    {
        get => _descriptionService;
        set
        {
            if (SetProperty(ref _descriptionService, value))
            {
                ErreurDescriptionService = string.Empty;
                ErreurFormulaireService = string.Empty;
            }
        }
    }

    public bool ServiceActif
    {
        get => _serviceActif;
        set
        {
            if (SetProperty(ref _serviceActif, value))
                ErreurFormulaireService = string.Empty;
        }
    }

    public string ErreurNomService { get => _erreurNomService; set => SetProperty(ref _erreurNomService, value); }
    public string ErreurDescriptionService { get => _erreurDescriptionService; set => SetProperty(ref _erreurDescriptionService, value); }

    public string ErreurFormulaireService
    {
        get => _erreurFormulaireService;
        set
        {
            if (SetProperty(ref _erreurFormulaireService, value))
                OnPropertyChanged(nameof(AErreurFormulaireService));
        }
    }

    public bool AErreurFormulaireService => !string.IsNullOrWhiteSpace(ErreurFormulaireService);

    public bool EnregistrementServiceEnCours
    {
        get => _enregistrementServiceEnCours;
        set
        {
            if (SetProperty(ref _enregistrementServiceEnCours, value))
            {
                EnregistrerServiceCommand.RaiseCanExecuteChanged();
                NouveauServiceCommand.RaiseCanExecuteChanged();
            }
        }
    }

    // ==================== PROPRIÉTÉS ONGLET TYPES DE VÊTEMENTS ====================

    public bool ListeTypesVide => !EstChargement && !AErreurChargement && TypesVetement.Count == 0;

    public TypeVetement? TypeSelectionne
    {
        get => _typeSelectionne;
        set
        {
            if (SetProperty(ref _typeSelectionne, value))
            {
                if (value is not null)
                    NomTypeVetement = value.Nom;
                ErreurNomType = string.Empty;
                ErreurFormulaireType = string.Empty;
                RenommerTypeCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string NomTypeVetement
    {
        get => _nomTypeVetement;
        set
        {
            if (SetProperty(ref _nomTypeVetement, value))
            {
                ErreurNomType = string.Empty;
                ErreurFormulaireType = string.Empty;
            }
        }
    }

    public string ErreurNomType { get => _erreurNomType; set => SetProperty(ref _erreurNomType, value); }

    public string ErreurFormulaireType
    {
        get => _erreurFormulaireType;
        set
        {
            if (SetProperty(ref _erreurFormulaireType, value))
                OnPropertyChanged(nameof(AErreurFormulaireType));
        }
    }

    public bool AErreurFormulaireType => !string.IsNullOrWhiteSpace(ErreurFormulaireType);

    public bool EnregistrementTypeEnCours
    {
        get => _enregistrementTypeEnCours;
        set
        {
            if (SetProperty(ref _enregistrementTypeEnCours, value))
            {
                AjouterTypeCommand.RaiseCanExecuteChanged();
                RenommerTypeCommand.RaiseCanExecuteChanged();
            }
        }
    }

    // ==================== PROPRIÉTÉS ONGLET GRILLE ====================

    public bool GrilleVide => !EstChargement && !AErreurChargement && (ServicesPourGrille.Count == 0 || LignesGrille.Count == 0);

    public int NombreModifications => _grille.NombreModifications;

    public bool AModifications => NombreModifications > 0;

    public string TexteModifications => $"{NombreModifications} modification(s) non enregistrée(s)";

    public bool AUneErreurGrille => _grille.AUneErreur;

    public bool EnregistrementGrilleEnCours
    {
        get => _enregistrementGrilleEnCours;
        set
        {
            if (SetProperty(ref _enregistrementGrilleEnCours, value))
                NotifierEtatGrille();
        }
    }

    public bool PeutEnregistrerGrille =>
        NombreModifications > 0 && !AUneErreurGrille && !EnregistrementGrilleEnCours;

    public bool PeutAnnulerGrille =>
        (NombreModifications > 0 || AUneErreurGrille) && !EnregistrementGrilleEnCours;

    // ==================== CHARGEMENT ====================

    public async Task ChargerDonneesAsync()
    {
        if (!VerifierAutorisation())
            return;

        EstChargement = true;
        ErreurChargement = string.Empty;

        try
        {
            var (services, types, tarifs) = await Task.Run(() =>
            {
                var s = _tarifService.ObtenirServices(seulementActifs: false);
                var t = _tarifService.ObtenirTypesVetement();
                var p = _tarifService.ObtenirTarifs();
                return (s, t, p);
            });

            MettreAJourCollections(services, types, tarifs);
        }
        catch (Exception ex)
        {
            Journal.Erreur("Impossible de charger les tarifs et services", ex);
            ErreurChargement = "Base de données injoignable. Vérifiez la connexion au serveur puis réessayez.";
            NotificationService.Erreur("Base de données injoignable. Impossible de charger les tarifs.");
        }
        finally
        {
            EstChargement = false;
            OnPropertyChanged(nameof(ListeServicesVide));
            OnPropertyChanged(nameof(ListeTypesVide));
            OnPropertyChanged(nameof(GrilleVide));
        }
    }

    private void MettreAJourCollections(List<Service> services, List<TypeVetement> types, List<Tarif> tarifs)
    {
        var idServiceSelectionne = ServiceSelectionne?.Id;
        var idTypeSelectionne = TypeSelectionne?.Id;

        Services.Clear();
        foreach (var service in services)
            Services.Add(new ServiceElementViewModel(service));

        if (idServiceSelectionne.HasValue)
            ServiceSelectionne = Services.FirstOrDefault(s => s.Id == idServiceSelectionne.Value);

        TypesVetement.Clear();
        foreach (var type in types)
            TypesVetement.Add(type);

        if (idTypeSelectionne.HasValue)
            TypeSelectionne = TypesVetement.FirstOrDefault(t => t.Id == idTypeSelectionne.Value);

        ServicesPourGrille = services;
        _grille.Charger(types, services, tarifs);
        ReconstruireLignesGrille(types, services);
        OnPropertyChanged(nameof(ListeServicesVide));
        OnPropertyChanged(nameof(ListeTypesVide));
        OnPropertyChanged(nameof(GrilleVide));
    }

    private void ReconstruireLignesGrille(IEnumerable<TypeVetement> types, IEnumerable<Service> services)
    {
        var listeServices = services.ToList();

        LignesGrille.Clear();
        foreach (var type in types)
        {
            var ligne = new LigneGrillePrixViewModel(type);
            foreach (var service in listeServices)
            {
                var cellule = new CelluleGrilleViewModel(
                    type.Id,
                    service.Id,
                    service.Actif,
                    _grille,
                    NotifierEtatGrille);
                ligne.Cellules[service.Id] = cellule;
            }
            LignesGrille.Add(ligne);
        }

        NotifierEtatGrille();
        GrilleReconstruite?.Invoke(this, EventArgs.Empty);
    }

    // ==================== ACTIONS SERVICES ====================

    private void NouveauService()
    {
        ServiceSelectionne = null;
        NomService = string.Empty;
        DescriptionService = string.Empty;
        ServiceActif = true;
        EffacerErreursService();
        FocusNomServiceDemande?.Invoke(this, EventArgs.Empty);
    }

    private void RemplirFormulaireService(Service? service)
    {
        EffacerErreursService();
        if (service is null)
        {
            NomService = string.Empty;
            DescriptionService = string.Empty;
            ServiceActif = true;
            return;
        }

        NomService = service.Nom;
        DescriptionService = service.Description ?? string.Empty;
        ServiceActif = service.Actif;
    }

    private void EffacerErreursService()
    {
        ErreurNomService = string.Empty;
        ErreurDescriptionService = string.Empty;
        ErreurFormulaireService = string.Empty;
    }

    private async Task EnregistrerServiceAsync()
    {
        if (!VerifierAutorisation())
            return;

        EffacerErreursService();
        EnregistrementServiceEnCours = true;

        try
        {
            var estCreation = ServiceSelectionne is null;
            var resultat = await Task.Run(() =>
            {
                if (estCreation)
                    return _tarifService.AjouterService(NomService, DescriptionService);

                return _tarifService.ModifierService(new Service
                {
                    Id = ServiceSelectionne!.Id,
                    Nom = NomService,
                    Description = DescriptionService,
                    Actif = ServiceActif
                });
            });

            if (!resultat.Succes)
            {
                AffecterErreurService(resultat.Message);
                return;
            }

            NotificationService.Succes(estCreation ? "Service ajouté" : "Service modifié");
            if (estCreation)
                NouveauService();

            await RechargerCatalogueEnPreservantGrilleAsync();
        }
        finally
        {
            EnregistrementServiceEnCours = false;
        }
    }

    private void AffecterErreurService(string message)
    {
        if (message.Contains("description", StringComparison.OrdinalIgnoreCase))
            ErreurDescriptionService = message;
        else if (message.Contains("nom", StringComparison.OrdinalIgnoreCase) ||
                 message.Contains("existe déjà", StringComparison.OrdinalIgnoreCase))
            ErreurNomService = message;
        else
            ErreurFormulaireService = message;
    }

    // ==================== ACTIONS TYPES DE VÊTEMENTS ====================

    private async Task AjouterTypeAsync()
    {
        if (!VerifierAutorisation())
            return;

        ErreurNomType = string.Empty;
        ErreurFormulaireType = string.Empty;
        EnregistrementTypeEnCours = true;

        try
        {
            var nom = NomTypeVetement;
            var resultat = await Task.Run(() => _tarifService.AjouterTypeVetement(nom));

            if (!resultat.Succes)
            {
                AffecterErreurType(resultat.Message);
                return;
            }

            TypeSelectionne = null;
            NomTypeVetement = string.Empty;
            NotificationService.Succes("Type de vêtement ajouté");
            await RechargerCatalogueEnPreservantGrilleAsync();
        }
        finally
        {
            EnregistrementTypeEnCours = false;
        }
    }

    private async Task RenommerTypeAsync()
    {
        if (!VerifierAutorisation() || TypeSelectionne is null)
            return;

        ErreurNomType = string.Empty;
        ErreurFormulaireType = string.Empty;
        EnregistrementTypeEnCours = true;

        try
        {
            var typeModifie = new TypeVetement
            {
                Id = TypeSelectionne.Id,
                Nom = NomTypeVetement
            };

            var resultat = await Task.Run(() => _tarifService.ModifierTypeVetement(typeModifie));
            if (!resultat.Succes)
            {
                AffecterErreurType(resultat.Message);
                return;
            }

            NotificationService.Succes("Type de vêtement renommé");
            await RechargerCatalogueEnPreservantGrilleAsync();
        }
        finally
        {
            EnregistrementTypeEnCours = false;
        }
    }

    private void AffecterErreurType(string message)
    {
        if (message.Contains("nom", StringComparison.OrdinalIgnoreCase) ||
            message.Contains("existe déjà", StringComparison.OrdinalIgnoreCase))
            ErreurNomType = message;
        else
            ErreurFormulaireType = message;
    }

    // ==================== ACTIONS GRILLE DES PRIX ====================

    private async Task EnregistrerGrilleAsync()
    {
        if (!VerifierAutorisation())
            return;

        ValidationEditionDemandee?.Invoke(this, EventArgs.Empty);

        if (_grille.AUneErreur || _grille.NombreModifications == 0)
            return;

        EnregistrementGrilleEnCours = true;
        try
        {
            var modifications = _grille.ObtenirModifications();
            var resultat = await Task.Run(() => _tarifService.EnregistrerGrille(modifications));

            if (!resultat.Succes)
            {
                NotificationService.Erreur(resultat.Message);
                return;
            }

            _grille.ValiderEnregistrement();
            RafraichirToutesCellules();
            NotificationService.Succes("Tarifs enregistrés");
        }
        finally
        {
            EnregistrementGrilleEnCours = false;
        }
    }

    private void AnnulerGrille()
    {
        AnnulationEditionDemandee?.Invoke(this, EventArgs.Empty);
        _grille.Annuler();
        RafraichirToutesCellules();
    }

    private void RafraichirToutesCellules()
    {
        foreach (var ligne in LignesGrille)
        {
            foreach (var cellule in ligne.Cellules.Values)
                cellule.RafraichirDepuisGrille();
        }

        NotifierEtatGrille();
    }

    private void NotifierEtatGrille()
    {
        OnPropertyChanged(nameof(NombreModifications));
        OnPropertyChanged(nameof(AModifications));
        OnPropertyChanged(nameof(TexteModifications));
        OnPropertyChanged(nameof(AUneErreurGrille));
        OnPropertyChanged(nameof(PeutEnregistrerGrille));
        OnPropertyChanged(nameof(PeutAnnulerGrille));
        EnregistrerGrilleCommand.RaiseCanExecuteChanged();
        AnnulerGrilleCommand.RaiseCanExecuteChanged();
    }

    /// <summary>
    /// Recharge services, types et tarifs après une modification de catalogue
    /// tout en réappliquant les saisies non encore enregistrées de la grille.
    /// </summary>
    private async Task RechargerCatalogueEnPreservantGrilleAsync()
    {
        var modifsEnCours = _grille.ObtenirModifications();

        try
        {
            var (services, types, tarifs) = await Task.Run(() =>
            {
                var s = _tarifService.ObtenirServices(seulementActifs: false);
                var t = _tarifService.ObtenirTypesVetement();
                var p = _tarifService.ObtenirTarifs();
                return (s, t, p);
            });

            MettreAJourCollections(services, types, tarifs);

            foreach (var m in modifsEnCours)
            {
                var texte = m.Prix.HasValue ? m.Prix.Value.ToString("0", CultureInfo.InvariantCulture) : string.Empty;
                _grille.DefinirTexte(m.TypeVetementId, m.ServiceId, texte);
            }

            RafraichirToutesCellules();
        }
        catch (Exception ex)
        {
            Journal.Erreur("Impossible de rafraîchir le catalogue des tarifs", ex);
            NotificationService.Erreur("Base de données injoignable lors du rafraîchissement.");
        }
    }

    // ==================== HELPERS ====================

    private bool VerifierAutorisation()
    {
        if (_peutAcceder())
            return true;

        NotificationService.Erreur("Accès refusé");
        return false;
    }

    private void OnParametresChanges(object? sender, EventArgs e)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is not null && !dispatcher.CheckAccess())
        {
            dispatcher.Invoke(() =>
            {
                OnPropertyChanged(nameof(Devise));
                OnPropertyChanged(nameof(LegendeGrille));
            });
            return;
        }

        OnPropertyChanged(nameof(Devise));
        OnPropertyChanged(nameof(LegendeGrille));
    }

    public void Dispose()
    {
        _parametresService.ParametresChanges -= OnParametresChanges;
    }
}
