using System.Collections.ObjectModel;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Services;

namespace Laundrypress.App.ViewModels;

public sealed class RetraitViewModel : ViewModelBase
{
    private DetailCommande? _detail;
    private string _ticket = string.Empty;
    private string _erreurRecherche = string.Empty;
    private string _montant = string.Empty;
    private string _erreurMontant = string.Empty;
    private bool _chargement;
    private bool _envoi;
    private bool _succesRetrait;
    private string _messageSucces = string.Empty;
    private int _pointsClient;
    private int _dernierPaiementId;
    private bool _paiementEnregistre;
    private ModePaiement _mode = ModePaiement.Especes;
    private int _revisionFocus;
    private bool _factureEnCours;
    private string _avertissementQr = string.Empty;

    public RetraitViewModel(string? ticketInitial = null)
    {
        Paiements = [];
        RechercherCommand = new RelayCommand(async _ => await RechercherAsync(), _ => !Chargement && !Envoi);
        EncaisserCommand = new RelayCommand(async _ => await EncaisserAsync(), _ => PeutEncaisser);
        RetirerCommand = new RelayCommand(async _ => await RetirerAsync(), _ => Evaluation.Autorise && !Envoi);
        NouveauRetraitCommand = new RelayCommand(NouveauRetrait);
        ImprimerDernierRecuCommand = new RelayCommand(async _ => await ImprimerRecuAsync(_dernierPaiementId), _ => _dernierPaiementId > 0);
        ImprimerRecuCommand = new RelayCommand(async p => { if (p is int id) await ImprimerRecuAsync(id); });
        FactureCommand = new RelayCommand(async () => await GenererFactureAsync(), () => ACommande && !FactureEnCours && App.Auth.PeutVoirRecette());
        SelectionnerModeCommand = new RelayCommand(p => { if (p is ModePaiement mode) Mode = mode; });
        MontantRapideCommand = new RelayCommand(p => { if (p is decimal montant) Montant = MonnaieHelper.FormaterNombre(montant); });
        if (!App.Auth.PeutAcceder("Retrait"))
        {
            NotificationService.Erreur("Accès refusé");
            return;
        }
        if (!string.IsNullOrWhiteSpace(ticketInitial)) { Ticket = ticketInitial; _ = RechercherAsync(); }
        else RevisionFocus++;
    }

    public event EventHandler? FocusTicketDemande;
    public ObservableCollection<PaiementDetail> Paiements { get; }
    public RelayCommand RechercherCommand { get; }
    public RelayCommand EncaisserCommand { get; }
    public RelayCommand RetirerCommand { get; }
    public RelayCommand NouveauRetraitCommand { get; }
    public RelayCommand ImprimerDernierRecuCommand { get; }
    public RelayCommand ImprimerRecuCommand { get; }
    public RelayCommand FactureCommand { get; }
    public RelayCommand SelectionnerModeCommand { get; }
    public RelayCommand MontantRapideCommand { get; }

    public string Ticket { get => _ticket; set { if (SetProperty(ref _ticket, value)) { ErreurRecherche = string.Empty; } } }
    public string ErreurRecherche { get => _erreurRecherche; private set => SetProperty(ref _erreurRecherche, value); }
    public string AvertissementQr { get => _avertissementQr; private set { if (SetProperty(ref _avertissementQr, value)) OnPropertyChanged(nameof(AfficherAvertissementQr)); } }
    public bool AfficherAvertissementQr => !string.IsNullOrWhiteSpace(AvertissementQr);
    public bool FactureEnCours { get => _factureEnCours; private set { if (SetProperty(ref _factureEnCours, value)) FactureCommand.RaiseCanExecuteChanged(); } }
    public string Montant { get => _montant; set { if (SetProperty(ref _montant, value)) { ValiderMontant(); NotifierCommandes(); } } }
    public string ErreurMontant { get => _erreurMontant; private set => SetProperty(ref _erreurMontant, value); }
    public bool Chargement { get => _chargement; private set { if (SetProperty(ref _chargement, value)) NotifierCommandes(); } }
    public bool Envoi { get => _envoi; private set { if (SetProperty(ref _envoi, value)) NotifierCommandes(); } }
    public bool SuccesRetrait { get => _succesRetrait; private set => SetProperty(ref _succesRetrait, value); }
    public bool PaiementEnregistre { get => _paiementEnregistre; private set => SetProperty(ref _paiementEnregistre, value); }
    public bool AUnRecu => _dernierPaiementId > 0;
    public string MessageSucces { get => _messageSucces; private set => SetProperty(ref _messageSucces, value); }
    public int PointsClient { get => _pointsClient; private set => SetProperty(ref _pointsClient, value); }
    public int RevisionFocus { get => _revisionFocus; private set { if (SetProperty(ref _revisionFocus, value)) FocusTicketDemande?.Invoke(this, EventArgs.Empty); } }
    public ModePaiement Mode { get => _mode; set { if (SetProperty(ref _mode, value)) OnPropertyChanged(nameof(Mode)); } }
    public DetailCommande? Detail { get => _detail; private set { if (SetProperty(ref _detail, value)) NotifierDetail(); } }
    public bool ACommande => Detail is not null;
    public bool PeutVoirFacture => App.Auth.PeutVoirRecette();
    public string PlaceholderMontant => $"Montant entier en {App.Parametres.Courants.Devise}";
    public bool EstVide => Detail is null && !Chargement;
    public string ClientNom => Detail?.Commande.ClientNom ?? string.Empty;
    public string ClientTelephone => TelephoneHelper.Formater(Detail?.Commande.ClientTelephone);
    public string TicketAffiche => Detail?.Commande.NumeroTicket ?? string.Empty;
    public string TotalTexte => MonnaieHelper.Formater(Detail?.Commande.MontantTotal ?? 0m, App.Parametres.Courants.Devise);
    public string PayeTexte => MonnaieHelper.Formater(Detail?.Commande.MontantPaye ?? 0m, App.Parametres.Courants.Devise);
    public string ResteTexte => MonnaieHelper.Formater(Detail?.Commande.ResteAPayer ?? 0m, App.Parametres.Courants.Devise);
    public bool Solde => Detail is not null && Detail.Commande.ResteAPayer <= 0;
    public string DateDepotTexte => Detail is null ? string.Empty : FormatDate.Complet(Detail.Commande.DateDepot);
    public string DatePrevueTexte => Detail is null ? string.Empty : FormatDate.Complet(Detail.Commande.DatePrevue);
    public string DateRetraitTexte => Detail?.Commande.DateRetrait is DateTime date ? FormatDate.Complet(date) : string.Empty;
    public bool Urgent => Detail?.Commande.Urgent == true;
    public bool EnRetard => Detail?.Commande.EstEnRetard ?? false;
    public string TexteRetrait => Evaluation.Message ?? "Remettre le linge";
    public EvaluationRetrait Evaluation => Detail is null
        ? new(false, CodeRefus.PasPret, "Recherchez une commande")
        : RegleRetrait.Evaluer(Detail.Commande.Statut, Detail.Commande.ResteAPayer, Detail.Commande.DateRetrait,
            Session.UtilisateurCourant?.Role, App.Parametres.Courants.Devise);
    public (decimal solde, decimal? moitie) MontantsRapides => PaiementCalculs.MontantsRapides(Detail?.Commande.ResteAPayer ?? 0m);
    public decimal SoldeRapide => MontantsRapides.solde;
    public decimal? MoitieRapide => MontantsRapides.moitie;
    public string LibelleSoldeRapide => $"Solde ({MonnaieHelper.Formater(SoldeRapide, App.Parametres.Courants.Devise)})";
    public string LibelleMoitieRapide => MoitieRapide.HasValue ? $"Moitié ({MonnaieHelper.Formater(MoitieRapide.Value, App.Parametres.Courants.Devise)})" : string.Empty;
    public bool PeutEncaisser
    {
        get
        {
            if (Detail is null || Envoi || Chargement || SuccesRetrait ||
                Detail.Commande.Statut is not (StatutCommande.Recu or StatutCommande.EnTraitement or StatutCommande.Pret) ||
                Detail.Commande.ResteAPayer <= 0) return false;
            var analyse = MonnaieHelper.AnalyserMontant(Montant);
            return analyse.Valide && analyse.Valeur is > 0 && analyse.Valeur <= Detail.Commande.ResteAPayer;
        }
    }
    public bool PeutRetirer => Evaluation.Autorise && !Envoi;
    public bool AfficherPaiement => Detail is not null && Detail.Commande.ResteAPayer > 0 &&
        Detail.Commande.Statut is StatutCommande.Recu or StatutCommande.EnTraitement or StatutCommande.Pret;

    public async Task RechercherAsync()
    {
        if (!App.Auth.PeutAcceder("Retrait")) { NotificationService.Erreur("Accès refusé"); return; }
        Chargement = true; ErreurRecherche = string.Empty; AvertissementQr = string.Empty; SuccesRetrait = false; PaiementEnregistre = false; _dernierPaiementId = 0; Paiements.Clear(); Detail = null;
        try
        {
            var qr = QrFactureHelper.Analyser(Ticket);
            decimal? totalEmission = null;
            if (qr.Format != FormatQrFacture.Inconnu || QrFactureHelper.SembleCharge(Ticket))
            {
                var secret = await App.SecretQr.ObtenirAsync();
                var validation = secret.Succes && secret.Valeur is not null ? ValidationScan.Evaluer(Ticket, secret.Valeur) : (false, null, secret.Message);
                if (!validation.Item1) { ErreurRecherche = validation.Item3; return; }
                if (qr.Total is null) { ErreurRecherche = "QR code non authentique : code de vérification invalide"; return; }
                totalEmission = qr.Total;
                Ticket = validation.Item2!;
            }
            var resultat = await App.Retraits.ObtenirPourRetraitAsync(Ticket);
            if (!resultat.Succes || resultat.Valeur is null) { ErreurRecherche = resultat.Message; return; }
            Detail = resultat.Valeur;
            if (totalEmission.HasValue && Math.Round(totalEmission.Value, 0, MidpointRounding.AwayFromZero) != Math.Round(Detail.Commande.MontantTotal, 0, MidpointRounding.AwayFromZero))
                AvertissementQr = "Ce QR code correspond à une ancienne version de la facture.";
            Montant = MonnaieHelper.FormaterNombre(Detail.Commande.ResteAPayer);
            await ChargerPaiementsAsync();
            var client = await Task.Run(() => App.Clients.ObtenirParId(Detail.Commande.ClientId));
            PointsClient = client.Valeur?.PointsFidelite ?? 0;
        }
        catch (Exception ex) { Journal.Erreur("Échec de la recherche de ticket sur Retrait", ex); ErreurRecherche = "Base de données injoignable. Vérifiez la connexion au serveur."; }
        finally { Chargement = false; NotifierDetail(); }
    }

    private async Task ChargerPaiementsAsync()
    {
        if (Detail is null) return;
        var resultat = await App.Paiements.ObtenirPaiementsAsync(Detail.Commande.Id);
        Paiements.Clear();
        if (resultat.Succes) foreach (var paiement in resultat.Valeur ?? []) Paiements.Add(paiement);
    }

    private async Task EncaisserAsync()
    {
        if (Detail is null || !PeutEncaisser) { ValiderMontant(); return; }
        var montant = MonnaieHelper.AnalyserMontant(Montant).Valeur!.Value;
        Envoi = true;
        try
        {
            var resultat = await App.Paiements.EnregistrerAsync(Detail.Commande.Id, montant, Mode);
            if (!resultat.Succes)
            {
                NotificationService.Erreur(resultat.Message);
                ErreurMontant = resultat.Message;
                if (resultat.Message.Contains("changé entre-temps", StringComparison.OrdinalIgnoreCase)) await RechercherAsync();
                return;
            }
            _dernierPaiementId = resultat.PaiementId;
            PaiementEnregistre = true;
            Detail.Commande.MontantPaye = resultat.NouveauMontantPaye;
            Montant = MonnaieHelper.FormaterNombre(resultat.NouveauResteAPayer);
            await ChargerPaiementsAsync();
            NotifierDetail();
            NotificationService.Succes("Paiement enregistré");
        }
        finally { Envoi = false; NotifierDetail(); }
    }

    private async Task RetirerAsync()
    {
        if (Detail is null || !Evaluation.Autorise || Envoi) return;
        Envoi = true;
        try
        {
            var resultat = await App.Retraits.RetirerAsync(Detail.Commande.Id);
            if (!resultat.Succes)
            {
                NotificationService.Erreur(resultat.Message);
                if (resultat.Message.Contains("modifiée", StringComparison.OrdinalIgnoreCase)) await RechercherAsync();
                return;
            }
            Detail.Commande.Statut = StatutCommande.Retire;
            Detail.Commande.DateRetrait = DateTime.Now;
            PointsClient = resultat.NouveauSoldePoints;
            MessageSucces = resultat.PointsGagnes > 0 ? $"+{resultat.PointsGagnes} point{(resultat.PointsGagnes > 1 ? "s" : string.Empty)} de fidélité" : "Aucun point gagné pour cette commande";
            SuccesRetrait = true;
            NotificationService.Succes("Linge remis au client");
        }
        finally { Envoi = false; NotifierDetail(); }
    }

    private async Task ImprimerRecuAsync(int id)
    {
        if (id <= 0) return;
        var resultat = await App.Recus.ApercuAsync(id);
        if (!resultat.Succes) NotificationService.Erreur(resultat.Message);
    }

    private async Task GenererFactureAsync()
    {
        if (Detail is null || !App.Auth.PeutVoirRecette() || FactureEnCours) return;
        FactureEnCours = true;
        try
        {
            var resultat = await App.Factures.SauvegarderAsync(Detail.Commande.Id);
if (resultat.Succes) NotificationService.Succes("Facture enregistrée", "Ouvrir le dossier", () => FactureService.OuvrirDossier(resultat.Valeur));
            else NotificationService.Erreur(resultat.Message);
        }
        catch (Exception ex) { Journal.Erreur("Création de la facture impossible", ex); NotificationService.Erreur("Impossible de créer la facture."); }
        finally { FactureEnCours = false; }
    }

    private void NouveauRetrait()
    {
        Detail = null; Paiements.Clear(); Ticket = string.Empty; Montant = string.Empty; ErreurRecherche = ErreurMontant = string.Empty;
        SuccesRetrait = false; PaiementEnregistre = false; _dernierPaiementId = 0; Mode = ModePaiement.Especes; NotifierDetail(); RevisionFocus++;
    }

    private void ValiderMontant()
    {
        if (Detail is null) { ErreurMontant = string.Empty; return; }
        var parse = MonnaieHelper.AnalyserMontant(Montant);
        if (!parse.Valide || !parse.Valeur.HasValue || parse.Valeur <= 0) ErreurMontant = "Saisissez un montant entier positif";
        else if (parse.Valeur > Detail.Commande.ResteAPayer) ErreurMontant = $"Le montant dépasse le reste à payer ({MonnaieHelper.Formater(Detail.Commande.ResteAPayer, App.Parametres.Courants.Devise)})";
        else ErreurMontant = string.Empty;
    }

    private void NotifierDetail()
    {
        OnPropertyChanged(nameof(Detail));
        foreach (var nom in new[] { nameof(ACommande), nameof(EstVide), nameof(PeutVoirFacture), nameof(PlaceholderMontant), nameof(ClientNom), nameof(ClientTelephone), nameof(TicketAffiche), nameof(TotalTexte), nameof(PayeTexte), nameof(ResteTexte), nameof(Solde), nameof(DateDepotTexte), nameof(DatePrevueTexte), nameof(DateRetraitTexte), nameof(Urgent), nameof(EnRetard), nameof(Evaluation), nameof(TexteRetrait), nameof(PeutEncaisser), nameof(PeutRetirer), nameof(AfficherPaiement), nameof(MontantsRapides), nameof(SoldeRapide), nameof(MoitieRapide), nameof(LibelleSoldeRapide), nameof(LibelleMoitieRapide), nameof(AUnRecu) }) OnPropertyChanged(nom);
        RechercherCommand.RaiseCanExecuteChanged(); EncaisserCommand.RaiseCanExecuteChanged(); RetirerCommand.RaiseCanExecuteChanged(); FactureCommand.RaiseCanExecuteChanged();
        ImprimerDernierRecuCommand.RaiseCanExecuteChanged();
    }
    private void NotifierCommandes() { EncaisserCommand.RaiseCanExecuteChanged(); RetirerCommand.RaiseCanExecuteChanged(); }
}
