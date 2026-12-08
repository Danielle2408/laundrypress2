using System.Collections.ObjectModel;
using System.Windows;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Services;

namespace Laundrypress.App.ViewModels;

/// <summary>
/// Élément de liste pour la colonne gauche de l'écran Clients (alimenté dans les FolderCard).
/// </summary>
public class ClientListeItemViewModel
{
    public ClientListeItemViewModel(Client client)
    {
        Client = client ?? throw new ArgumentNullException(nameof(client));
        TelephoneFormate = TelephoneHelper.Formater(client.Telephone);
    }

    public Client Client { get; }
    public int Id => Client.Id;
    public string Nom => Client.Nom;
    public string TelephoneFormate { get; }

    public string EmailAffiche => string.IsNullOrWhiteSpace(Client.Email)
        ? "Aucun e-mail"
        : Client.Email;

    public bool AEmail => !string.IsNullOrWhiteSpace(Client.Email);

    public string AdresseAffichee => string.IsNullOrWhiteSpace(Client.Adresse)
        ? "Adresse non renseignée"
        : Client.Adresse;

    public bool AAdresse => !string.IsNullOrWhiteSpace(Client.Adresse);

    public int PointsFidelite => Client.PointsFidelite;

    public string PointsTexte => Client.PointsFidelite <= 1
        ? $"{Client.PointsFidelite} point"
        : $"{Client.PointsFidelite} points";
}

/// <summary>
/// Ligne du tableau d'historique des commandes d'un client.
/// </summary>
public class HistoriqueCommandeItemViewModel
{
    private readonly Commande _commande;
    private readonly string _devise;

    public HistoriqueCommandeItemViewModel(Commande commande, string devise)
    {
        _commande = commande ?? throw new ArgumentNullException(nameof(commande));
        _devise = devise;
    }

    public string NumeroTicket => _commande.NumeroTicket;
    public DateTime DateDepot => _commande.DateDepot;
    public string DateDepotFormatee => _commande.DateDepot.ToString("dd/MM/yyyy HH:mm");
    public StatutCommande Statut => _commande.Statut;
    public bool EstEnRetard => _commande.EstEnRetard;
    public decimal MontantTotal => _commande.MontantTotal;
    public string TotalFormate => MonnaieHelper.Formater(_commande.MontantTotal, _devise);
}

/// <summary>
/// ViewModel de l'écran Clients (M4) : recherche instantanée temporisée (250 ms),
/// fiche client avec validation par champ, jauge de fidélité et historique des commandes.
/// </summary>
public class ClientsViewModel : ViewModelBase, IDisposable
{
    private const int LimiteRecherche = 200;
    private const int DelaiRechercheMs = 250;

    private readonly ClientService _clientService;
    private readonly FideliteService _fideliteService;
    private readonly IParametresService _parametresService;
    private readonly Func<bool> _peutAccederClients;
    private readonly Func<bool> _peutAccederDepot;
    private readonly Func<string, bool> _confirmer;

    private CancellationTokenSource? _ctsDebounce;
    private long _sequenceRecherche;
    private long _sequenceHistorique;
    private bool _ignoreVerificationModifications;

    private bool _estAutorise = true;
    private bool _estChargement;
    private string _erreurChargement = string.Empty;

    private string _texteRecherche = string.Empty;
    private int _totalClients;
    private ClientListeItemViewModel? _clientSelectionne;
    private bool _estNouveauClient;
    private int _ongletSelectionneIndex;

    // Champs du formulaire Informations
    private string _nom = string.Empty;
    private string _telephone = string.Empty;
    private string _email = string.Empty;
    private string _adresse = string.Empty;
    private bool _accepteWhatsApp;
    private bool _accepteWhatsAppInitial;

    // Copie de référence pour détecter les modifications non enregistrées
    private string _nomInitial = string.Empty;
    private string _telephoneInitial = string.Empty;
    private string _emailInitial = string.Empty;
    private string _adresseInitial = string.Empty;

    private string _erreurNom = string.Empty;
    private string _erreurTelephone = string.Empty;
    private string _erreurEmail = string.Empty;
    private string _erreurAdresse = string.Empty;
    private string _erreurFormulaire = string.Empty;
    private bool _enregistrementEnCours;

    // Onglet Historique
    private bool _estChargementHistorique;
    private string _erreurHistorique = string.Empty;

    public ClientsViewModel()
        : this(
            App.Clients,
            App.Fidelite,
            App.Parametres,
            () => App.Auth.PeutAcceder(Ecrans.Clients),
            () => App.Auth.PeutAcceder(Ecrans.Depot),
            question => MessageService.Confirmer(question))
    {
    }

    public ClientsViewModel(
        ClientService clientService,
        FideliteService fideliteService,
        IParametresService parametresService,
        Func<bool> peutAccederClients,
        Func<bool> peutAccederDepot,
        Func<string, bool>? confirmer = null)
    {
        _clientService = clientService ?? throw new ArgumentNullException(nameof(clientService));
        _fideliteService = fideliteService ?? throw new ArgumentNullException(nameof(fideliteService));
        _parametresService = parametresService ?? throw new ArgumentNullException(nameof(parametresService));
        _peutAccederClients = peutAccederClients ?? throw new ArgumentNullException(nameof(peutAccederClients));
        _peutAccederDepot = peutAccederDepot ?? throw new ArgumentNullException(nameof(peutAccederDepot));
        _confirmer = confirmer ?? (question => MessageService.Confirmer(question));

        _parametresService.ParametresChanges += OnParametresChanges;

        RechargerCommand = new RelayCommand(() => _ = ChargerClientsAsync());
        NouveauClientCommand = new RelayCommand(DemarrerNouveauClient, () => EstAutorise && !EnregistrementEnCours);
        EffacerRechercheCommand = new RelayCommand(EffacerRecherche, () => EstAutorise && ATexteRecherche);
        EnregistrerCommand = new RelayCommand(() => _ = EnregistrerAsync(), () => EstAutorise && !EnregistrementEnCours);
        SupprimerCommand = new RelayCommand(() => _ = SupprimerAsync(), () => EstClientExistant && !EnregistrementEnCours);
        NouveauDepotCommand = new RelayCommand(AllerVersNouveauDepot, () => PeutCreerDepot);

        _ = ChargerInitialAsync();
    }

    public event EventHandler? FocusNomDemande;
    public event EventHandler<bool>? ProgressionFideliteActualisee;

    // ==================== COLLECTIONS ====================

    public ObservableCollection<ClientListeItemViewModel> Clients { get; } = [];
    public ObservableCollection<HistoriqueCommandeItemViewModel> Historique { get; } = [];

    // ==================== COMMANDES ====================

    public RelayCommand RechargerCommand { get; }
    public RelayCommand NouveauClientCommand { get; }
    public RelayCommand EffacerRechercheCommand { get; }
    public RelayCommand EnregistrerCommand { get; }
    public RelayCommand SupprimerCommand { get; }
    public RelayCommand NouveauDepotCommand { get; }

    // ==================== ÉTAT GÉNÉRAL & AUTORISATION ====================

    public bool EstAutorise
    {
        get => _estAutorise;
        private set
        {
            if (SetProperty(ref _estAutorise, value))
                NotifierEtatsAffichage();
        }
    }

    public bool EstChargement
    {
        get => _estChargement;
        private set
        {
            if (SetProperty(ref _estChargement, value))
                NotifierEtatsAffichage();
        }
    }

    public string ErreurChargement
    {
        get => _erreurChargement;
        private set
        {
            if (SetProperty(ref _erreurChargement, value))
            {
                OnPropertyChanged(nameof(AErreurChargement));
                NotifierEtatsAffichage();
            }
        }
    }

    public bool AErreurChargement => !string.IsNullOrWhiteSpace(ErreurChargement);

    // ==================== RECHERCHE & LISTE ====================

    public string TexteRecherche
    {
        get => _texteRecherche;
        set
        {
            if (SetProperty(ref _texteRecherche, value))
            {
                OnPropertyChanged(nameof(ATexteRecherche));
                OnPropertyChanged(nameof(TitreAucunResultat));
                EffacerRechercheCommand.RaiseCanExecuteChanged();
                PlanifierRechercheTemporisee();
            }
        }
    }

    public bool ATexteRecherche => !string.IsNullOrEmpty(TexteRecherche);

    public int TotalClients
    {
        get => _totalClients;
        private set
        {
            if (SetProperty(ref _totalClients, value))
            {
                OnPropertyChanged(nameof(TexteCompteur));
                OnPropertyChanged(nameof(EstLimiteDepassee));
            }
        }
    }

    public string TexteCompteur => TotalClients <= 1
        ? $"{TotalClients} client"
        : $"{TotalClients} clients";

    public bool EstLimiteDepassee => TotalClients > Clients.Count;

    public bool AucunClientEnBase =>
        EstAutorise && !EstChargement && !AErreurChargement && Clients.Count == 0 && string.IsNullOrWhiteSpace(TexteRecherche);

    public bool AucunResultatRecherche =>
        EstAutorise && !EstChargement && !AErreurChargement && Clients.Count == 0 && !string.IsNullOrWhiteSpace(TexteRecherche);

    public string TitreAucunResultat => $"Aucun résultat pour « {TexteRecherche.Trim()} »";

    public ClientListeItemViewModel? ClientSelectionne
    {
        get => _clientSelectionne;
        set
        {
            if (ReferenceEquals(_clientSelectionne, value))
                return;

            // Protège la saisie en cours contre une perte accidentelle lors d'un clic sur la liste
            if (!_ignoreVerificationModifications && AModificationsNonEnregistrees)
            {
                if (!_confirmer("Abandonner les modifications en cours ?"))
                {
                    RestaurerSelectionVisuelle();
                    return;
                }
            }

            if (SetProperty(ref _clientSelectionne, value))
            {
                if (value is not null)
                {
                    EstNouveauClient = false;
                    ChargerClientDansFormulaire(value.Client);
                    _ = ChargerHistoriqueAsync(value.Id);
                }
                else if (!EstNouveauClient)
                {
                    ReinitialiserFormulaire(conserverTexte: false);
                    Historique.Clear();
                }

                NotifierFicheEtFidelite(reinitialiserBarre: true);
            }
        }
    }

    // ==================== FICHE & FIDÉLITÉ ====================

    public bool EstNouveauClient
    {
        get => _estNouveauClient;
        private set
        {
            if (SetProperty(ref _estNouveauClient, value))
                NotifierEtatsAffichage();
        }
    }

    public bool EstClientExistant => ClientSelectionne is not null && !EstNouveauClient;

    public bool EstFicheAffichee => EstAutorise && !AErreurChargement && (EstNouveauClient || ClientSelectionne is not null);

    public bool AucunClientSelectionne => EstAutorise && !AErreurChargement && !EstFicheAffichee;

    public string TitreFiche => EstNouveauClient
        ? "Nouveau client"
        : ClientSelectionne?.Nom ?? string.Empty;

    public string SousTitreFiche => EstNouveauClient
        ? "Renseignez les coordonnées du nouveau client"
        : ClientSelectionne?.TelephoneFormate ?? string.Empty;

    public int OngletSelectionneIndex
    {
        get => _ongletSelectionneIndex;
        set => SetProperty(ref _ongletSelectionneIndex, value);
    }

    public int PointsClientCourant => EstNouveauClient ? 0 : ClientSelectionne?.PointsFidelite ?? 0;

    public int SeuilPointsRemise => _parametresService.Courants.SeuilPointsRemise;

    public int RemiseFidelitePourcent => _parametresService.Courants.RemiseFidelitePourcent;

    public bool RemiseDisponible => !EstNouveauClient && _fideliteService.PeutUtiliserRemise(PointsClientCourant);

    public double PourcentageProgressionFidelite
    {
        get
        {
            var seuil = SeuilPointsRemise;
            if (seuil <= 0)
                return 0d;

            return Math.Clamp(PointsClientCourant * 100.0 / seuil, 0d, 100.0);
        }
    }

    public string TextePointsCourant => PointsClientCourant <= 1
        ? $"{PointsClientCourant} point"
        : $"{PointsClientCourant} points";

    public string TexteProgressionFidelite
    {
        get
        {
            if (RemiseDisponible)
                return $"{PointsClientCourant} / {SeuilPointsRemise} points — seuil atteint";

            return $"{PointsClientCourant} / {SeuilPointsRemise} points avant une remise de {RemiseFidelitePourcent} %";
        }
    }

    public string TexteBadgeRemise => $"Remise de {RemiseFidelitePourcent} % disponible";

    // ==================== CHAMPS DU FORMULAIRE ====================

    public string Nom
    {
        get => _nom;
        set
        {
            if (SetProperty(ref _nom, value))
            {
                ErreurNom = string.Empty;
                ErreurFormulaire = string.Empty;
            }
        }
    }

    public string Telephone
    {
        get => _telephone;
        set
        {
            if (SetProperty(ref _telephone, value))
            {
                ErreurTelephone = string.Empty;
                ErreurFormulaire = string.Empty;
            }
        }
    }

    public string Email
    {
        get => _email;
        set
        {
            if (SetProperty(ref _email, value))
            {
                ErreurEmail = string.Empty;
                ErreurFormulaire = string.Empty;
            }
        }
    }

    public string Adresse
    {
        get => _adresse;
        set
        {
            if (SetProperty(ref _adresse, value))
            {
                ErreurAdresse = string.Empty;
                ErreurFormulaire = string.Empty;
            }
        }
    }

    public bool AccepteWhatsApp { get => _accepteWhatsApp; set { if (SetProperty(ref _accepteWhatsApp, value)) OnPropertyChanged(nameof(AModificationsNonEnregistrees)); } }

    public string ErreurNom { get => _erreurNom; private set => SetProperty(ref _erreurNom, value); }
    public string ErreurTelephone { get => _erreurTelephone; private set => SetProperty(ref _erreurTelephone, value); }
    public string ErreurEmail { get => _erreurEmail; private set => SetProperty(ref _erreurEmail, value); }
    public string ErreurAdresse { get => _erreurAdresse; private set => SetProperty(ref _erreurAdresse, value); }

    public string ErreurFormulaire
    {
        get => _erreurFormulaire;
        private set
        {
            if (SetProperty(ref _erreurFormulaire, value))
                OnPropertyChanged(nameof(AErreurFormulaire));
        }
    }

    public bool AErreurFormulaire => !string.IsNullOrWhiteSpace(ErreurFormulaire);

    public bool EnregistrementEnCours
    {
        get => _enregistrementEnCours;
        private set
        {
            if (SetProperty(ref _enregistrementEnCours, value))
            {
                NouveauClientCommand.RaiseCanExecuteChanged();
                EnregistrerCommand.RaiseCanExecuteChanged();
                SupprimerCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool AModificationsNonEnregistrees =>
        EstFicheAffichee &&
        (!string.Equals(Nom, _nomInitial, StringComparison.Ordinal) ||
         !string.Equals(Telephone, _telephoneInitial, StringComparison.Ordinal) ||
         !string.Equals(Email, _emailInitial, StringComparison.Ordinal) ||
         !string.Equals(Adresse, _adresseInitial, StringComparison.Ordinal) || _accepteWhatsApp != _accepteWhatsAppInitial);

    // ==================== ONGLET HISTORIQUE ====================

    public bool EstChargementHistorique
    {
        get => _estChargementHistorique;
        private set
        {
            if (SetProperty(ref _estChargementHistorique, value))
                OnPropertyChanged(nameof(HistoriqueVide));
        }
    }

    public string ErreurHistorique
    {
        get => _erreurHistorique;
        private set
        {
            if (SetProperty(ref _erreurHistorique, value))
            {
                OnPropertyChanged(nameof(AErreurHistorique));
                OnPropertyChanged(nameof(HistoriqueVide));
            }
        }
    }

    public bool AErreurHistorique => !string.IsNullOrWhiteSpace(ErreurHistorique);

    public bool HistoriqueVide =>
        EstFicheAffichee && !EstChargementHistorique && !AErreurHistorique && Historique.Count == 0;

    public bool PeutCreerDepot => !EstNouveauClient && _peutAccederDepot();

    public string? TexteActionHistoriqueVide => PeutCreerDepot ? "Nouveau dépôt" : null;

    // ==================== CHARGEMENT & RECHERCHE ====================

    private async Task ChargerInitialAsync()
    {
        if (!VerifierAutorisation())
            return;

        await ChargerClientsAsync();
    }

    private void PlanifierRechercheTemporisee()
    {
        if (!VerifierAutorisation())
            return;

        _ctsDebounce?.Cancel();
        _ctsDebounce?.Dispose();
        _ctsDebounce = new CancellationTokenSource();
        var token = _ctsDebounce.Token;

        _ = ExecuterRechercheApresDelaiAsync(token);
    }

    private async Task ExecuterRechercheApresDelaiAsync(CancellationToken token)
    {
        try
        {
            await Task.Delay(DelaiRechercheMs, token);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (token.IsCancellationRequested)
            return;

        await ChargerClientsAsync(afficherVoile: false);
    }

    public async Task ChargerClientsAsync(int? idASelectionner = null, bool afficherVoile = true)
    {
        if (!VerifierAutorisation())
            return;

        var numeroRequete = Interlocked.Increment(ref _sequenceRecherche);
        var critere = TexteRecherche;

        if (afficherVoile)
            EstChargement = true;
        ErreurChargement = string.Empty;

        try
        {
            var resultat = await Task.Run(() => _clientService.Rechercher(critere, LimiteRecherche));

            // Si une frappe plus récente a lancé une nouvelle requête, on ignore ce résultat périmé
            if (numeroRequete != Volatile.Read(ref _sequenceRecherche))
                return;

            if (!resultat.Succes)
            {
                ErreurChargement = resultat.Message;
                NotificationService.Erreur(resultat.Message);
                return;
            }

            AppliquerResultatsRecherche(resultat.Clients, resultat.Total, idASelectionner);
        }
        finally
        {
            if (afficherVoile && numeroRequete == Volatile.Read(ref _sequenceRecherche))
                EstChargement = false;

            NotifierEtatsAffichage();
        }
    }

    private void AppliquerResultatsRecherche(List<Client> clients, int total, int? idASelectionner)
    {
        var idCible = idASelectionner ?? ClientSelectionne?.Id;

        _ignoreVerificationModifications = true;
        try
        {
            Clients.Clear();
            foreach (var client in clients)
                Clients.Add(new ClientListeItemViewModel(client));

            TotalClients = total;
            OnPropertyChanged(nameof(EstLimiteDepassee));

            if (idCible.HasValue)
            {
                var correspondant = Clients.FirstOrDefault(c => c.Id == idCible.Value);
                if (correspondant is not null)
                {
                    _clientSelectionne = correspondant;
                    OnPropertyChanged(nameof(ClientSelectionne));

                    if (idASelectionner.HasValue)
                    {
                        EstNouveauClient = false;
                        ChargerClientDansFormulaire(correspondant.Client);
                    }

                    NotifierFicheEtFidelite(reinitialiserBarre: idASelectionner.HasValue);
                }
                else if (!EstNouveauClient && !AModificationsNonEnregistrees)
                {
                    _clientSelectionne = null;
                    OnPropertyChanged(nameof(ClientSelectionne));
                    ReinitialiserFormulaire(conserverTexte: false);
                    Historique.Clear();
                    NotifierFicheEtFidelite(reinitialiserBarre: true);
                }
            }
        }
        finally
        {
            _ignoreVerificationModifications = false;
        }
    }

    private async Task ChargerHistoriqueAsync(int clientId)
    {
        var numero = Interlocked.Increment(ref _sequenceHistorique);
        EstChargementHistorique = true;
        ErreurHistorique = string.Empty;
        Historique.Clear();

        try
        {
            var resultat = await Task.Run(() => _clientService.ObtenirHistorique(clientId));
            if (numero != Volatile.Read(ref _sequenceHistorique))
                return;

            if (!resultat.Succes)
            {
                ErreurHistorique = resultat.Message;
                return;
            }

            var devise = _parametresService.Courants.Devise;
            foreach (var commande in resultat.Valeur ?? [])
                Historique.Add(new HistoriqueCommandeItemViewModel(commande, devise));
        }
        finally
        {
            if (numero == Volatile.Read(ref _sequenceHistorique))
            {
                EstChargementHistorique = false;
                OnPropertyChanged(nameof(HistoriqueVide));
            }
        }
    }

    // ==================== ACTIONS FORMULAIRE ====================

    private void DemarrerNouveauClient()
    {
        if (!VerifierAutorisation())
            return;

        if (AModificationsNonEnregistrees && !_confirmer("Abandonner les modifications en cours ?"))
            return;

        _ignoreVerificationModifications = true;
        try
        {
            _clientSelectionne = null;
            OnPropertyChanged(nameof(ClientSelectionne));
        }
        finally
        {
            _ignoreVerificationModifications = false;
        }

        EstNouveauClient = true;
        OngletSelectionneIndex = 0;
        ReinitialiserFormulaire(conserverTexte: false);
        Historique.Clear();
        ErreurHistorique = string.Empty;

        NotifierFicheEtFidelite(reinitialiserBarre: true);
        FocusNomDemande?.Invoke(this, EventArgs.Empty);
    }

    private void EffacerRecherche()
    {
        TexteRecherche = string.Empty;
    }

    private async Task EnregistrerAsync()
    {
        if (!VerifierAutorisation())
            return;

        EffacerErreursFormulaire();
        EnregistrementEnCours = true;

        try
        {
            var estCreation = EstNouveauClient || ClientSelectionne is null;
            var aEnregistrer = new Client
            {
                Id = estCreation ? 0 : ClientSelectionne!.Id,
                Nom = Nom,
                Telephone = Telephone,
                Email = Email,
                Adresse = Adresse,
                AccepteWhatsApp = AccepteWhatsApp,
                PointsFidelite = estCreation ? 0 : ClientSelectionne!.PointsFidelite,
                CreeLe = estCreation ? DateTime.Now : ClientSelectionne!.Client.CreeLe
            };

            var resultat = await Task.Run(() =>
                estCreation ? _clientService.Ajouter(aEnregistrer) : _clientService.Modifier(aEnregistrer));

            if (!resultat.Succes)
            {
                AppliquerErreursResultat(resultat);
                return;
            }

            var enregistre = resultat.Client!;
            NotificationService.Succes(estCreation ? "Client ajouté" : "Client modifié");

            // Si une recherche filtrait la liste lors d'une création, on la réinitialise
            // afin que le nouveau client soit visible et sélectionné immédiatement dans la liste.
            if (estCreation && !string.IsNullOrWhiteSpace(TexteRecherche))
            {
                _ctsDebounce?.Cancel();
                _texteRecherche = string.Empty;
                OnPropertyChanged(nameof(TexteRecherche));
                OnPropertyChanged(nameof(ATexteRecherche));
                EffacerRechercheCommand.RaiseCanExecuteChanged();
            }

            ChargerClientDansFormulaire(enregistre);
            await ChargerClientsAsync(idASelectionner: enregistre.Id, afficherVoile: false);

            if (estCreation)
                await ChargerHistoriqueAsync(enregistre.Id);
        }
        finally
        {
            EnregistrementEnCours = false;
        }
    }

    private async Task SupprimerAsync()
    {
        if (!VerifierAutorisation() || ClientSelectionne is null || EstNouveauClient)
            return;

        var cible = ClientSelectionne;
        if (!_confirmer($"Supprimer le client « {cible.Nom} » ?"))
            return;

        EnregistrementEnCours = true;
        try
        {
            var resultat = await Task.Run(() => _clientService.Supprimer(cible.Id));
            if (!resultat.Succes)
            {
                NotificationService.Erreur(resultat.Message);
                return;
            }

            NotificationService.Succes("Client supprimé");

            _ignoreVerificationModifications = true;
            try
            {
                _clientSelectionne = null;
                OnPropertyChanged(nameof(ClientSelectionne));
                EstNouveauClient = false;
                ReinitialiserFormulaire(conserverTexte: false);
                Historique.Clear();
            }
            finally
            {
                _ignoreVerificationModifications = false;
            }

            await ChargerClientsAsync(afficherVoile: false);
            NotifierFicheEtFidelite(reinitialiserBarre: true);
        }
        finally
        {
            EnregistrementEnCours = false;
        }
    }

    private void AllerVersNouveauDepot()
    {
        if (!_peutAccederDepot())
        {
            NotificationService.Erreur("Accès refusé");
            return;
        }

        if (AModificationsNonEnregistrees && !_confirmer("Abandonner les modifications en cours ?"))
            return;

        var parametre = EstClientExistant && ClientSelectionne is not null
            ? new ParametreDepotClient(ClientSelectionne.Id)
            : null;
        NavigationService.Naviguer(Ecrans.Depot, parametre);
    }

    // ==================== HELPERS INTERNES ====================

    private void ChargerClientDansFormulaire(Client client)
    {
        EffacerErreursFormulaire();

        var telephoneFormate = TelephoneHelper.Formater(client.Telephone);
        var email = client.Email ?? string.Empty;
        var adresse = client.Adresse ?? string.Empty;

        _nomInitial = client.Nom;
        _telephoneInitial = telephoneFormate;
        _emailInitial = email;
        _adresseInitial = adresse;
        _accepteWhatsAppInitial = client.AccepteWhatsApp;

        _nom = client.Nom;
        _telephone = telephoneFormate;
        _email = email;
        _adresse = adresse;
        AccepteWhatsApp = client.AccepteWhatsApp;

        OnPropertyChanged(nameof(Nom));
        OnPropertyChanged(nameof(Telephone));
        OnPropertyChanged(nameof(Email));
        OnPropertyChanged(nameof(Adresse));
    }

    private void ReinitialiserFormulaire(bool conserverTexte)
    {
        EffacerErreursFormulaire();

        if (!conserverTexte)
        {
            _nomInitial = string.Empty;
            _telephoneInitial = string.Empty;
            _emailInitial = string.Empty;
            _adresseInitial = string.Empty;
            _accepteWhatsAppInitial = false;

            _nom = string.Empty;
            _telephone = string.Empty;
            _email = string.Empty;
            _adresse = string.Empty;
            AccepteWhatsApp = false;

            OnPropertyChanged(nameof(Nom));
            OnPropertyChanged(nameof(Telephone));
            OnPropertyChanged(nameof(Email));
            OnPropertyChanged(nameof(Adresse));
        }
    }

    private void EffacerErreursFormulaire()
    {
        ErreurNom = string.Empty;
        ErreurTelephone = string.Empty;
        ErreurEmail = string.Empty;
        ErreurAdresse = string.Empty;
        ErreurFormulaire = string.Empty;
    }

    private void AppliquerErreursResultat(ResultatClient resultat)
    {
        if (resultat.Erreurs.Count == 0)
        {
            ErreurFormulaire = resultat.Message;
            return;
        }

        if (resultat.Erreurs.TryGetValue(nameof(Client.Nom), out var errNom))
            ErreurNom = errNom;
        if (resultat.Erreurs.TryGetValue(nameof(Client.Telephone), out var errTel))
            ErreurTelephone = errTel;
        if (resultat.Erreurs.TryGetValue(nameof(Client.Email), out var errEmail))
            ErreurEmail = errEmail;
        if (resultat.Erreurs.TryGetValue(nameof(Client.Adresse), out var errAdresse))
            ErreurAdresse = errAdresse;
    }

    private bool VerifierAutorisation()
    {
        if (_peutAccederClients())
        {
            EstAutorise = true;
            return true;
        }

        EstAutorise = false;
        NotificationService.Erreur("Accès refusé");
        return false;
    }

    private void RestaurerSelectionVisuelle()
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is not null)
            dispatcher.BeginInvoke(() => OnPropertyChanged(nameof(ClientSelectionne)));
        else
            OnPropertyChanged(nameof(ClientSelectionne));
    }

    private void NotifierEtatsAffichage()
    {
        OnPropertyChanged(nameof(AucunClientEnBase));
        OnPropertyChanged(nameof(AucunResultatRecherche));
        OnPropertyChanged(nameof(EstClientExistant));
        OnPropertyChanged(nameof(EstFicheAffichee));
        OnPropertyChanged(nameof(AucunClientSelectionne));
        OnPropertyChanged(nameof(PeutCreerDepot));
        OnPropertyChanged(nameof(TexteActionHistoriqueVide));
        SupprimerCommand.RaiseCanExecuteChanged();
        NouveauClientCommand.RaiseCanExecuteChanged();
        NouveauDepotCommand.RaiseCanExecuteChanged();
    }

    private void NotifierFicheEtFidelite(bool reinitialiserBarre)
    {
        NotifierEtatsAffichage();
        OnPropertyChanged(nameof(TitreFiche));
        OnPropertyChanged(nameof(SousTitreFiche));
        OnPropertyChanged(nameof(PointsClientCourant));
        OnPropertyChanged(nameof(SeuilPointsRemise));
        OnPropertyChanged(nameof(RemiseFidelitePourcent));
        OnPropertyChanged(nameof(RemiseDisponible));
        OnPropertyChanged(nameof(PourcentageProgressionFidelite));
        OnPropertyChanged(nameof(TextePointsCourant));
        OnPropertyChanged(nameof(TexteProgressionFidelite));
        OnPropertyChanged(nameof(TexteBadgeRemise));
        OnPropertyChanged(nameof(HistoriqueVide));

        ProgressionFideliteActualisee?.Invoke(this, reinitialiserBarre);
    }

    private void OnParametresChanges(object? sender, EventArgs e)
    {
        void Rafraichir()
        {
            NotifierFicheEtFidelite(reinitialiserBarre: false);
            if (ClientSelectionne is not null && !EstNouveauClient)
                _ = ChargerHistoriqueAsync(ClientSelectionne.Id);
        }

        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is not null && !dispatcher.CheckAccess())
            dispatcher.Invoke(Rafraichir);
        else
            Rafraichir();
    }

    public void Dispose()
    {
        _parametresService.ParametresChanges -= OnParametresChanges;
        _ctsDebounce?.Cancel();
        _ctsDebounce?.Dispose();
    }
}
