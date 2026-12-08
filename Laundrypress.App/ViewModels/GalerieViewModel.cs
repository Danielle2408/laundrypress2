#if DEBUG
using System.Collections.ObjectModel;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Services;

namespace Laundrypress.App.ViewModels;

/// <summary>
/// Ligne de démonstration réaliste pour le tableau de la galerie des composants.
/// </summary>
public record ExempleCommandeGalerie(
    string NumeroTicket,
    string Client,
    string Articles,
    string MontantAffiche,
    StatutCommande Statut,
    bool EstEnRetard);

/// <summary>
/// TEMPORAIRE : ViewModel de la galerie des composants (à supprimer avant la v1.0).
/// </summary>
public class GalerieViewModel : ViewModelBase
{
    private string _nomClient = string.Empty;
    private string _telephoneErreur = "677";
    private string _motDePasse = string.Empty;
    private DateTime? _datePrevue = DateTime.Today.AddDays(3);
    private string _modePaiementSelectionne = "Espèces";
    private bool _modeUrgent = true;
    private bool _chargementActif;

    public GalerieViewModel()
    {
        ModesPaiement = ["Espèces", "Mobile Money", "Carte"];

        CommandesExemple =
        [
            new ExempleCommandeGalerie("PR-20261128-0001", "Jean-Paul Mbarga",    "3 chemises (Lavage), 1 pantalon", "2 200 FCFA", StatutCommande.Recu,         false),
            new ExempleCommandeGalerie("PR-20261128-0002", "Aminatou Bello",      "1 costume (Nettoyage à sec)",     "4 000 FCFA", StatutCommande.EnTraitement, true),
            new ExempleCommandeGalerie("PR-20261128-0003", "Sandrine Ngono",      "2 robes, 1 jupe (Repassage)",     "2 400 FCFA", StatutCommande.Pret,         false),
            new ExempleCommandeGalerie("PR-20261128-0004", "Emmanuel Fotso",      "1 couverture (Lavage)",           "2 500 FCFA", StatutCommande.Retire,       false),
            new ExempleCommandeGalerie("PR-20261128-0005", "Chantal Tchatchoua",  "4 draps (Lavage)",                "4 800 FCFA", StatutCommande.Pret,         true),
            new ExempleCommandeGalerie("PR-20261128-0006", "Brice Kamga",         "2 vestes (Nettoyage à sec)",      "5 000 FCFA", StatutCommande.Annule,       false)
        ];

        TesterDialogInfoCommand = new RelayCommand(() =>
            MessageService.Info("Les tarifs ont bien été enregistrés pour l'ensemble du pressing.", "Tarifs mis à jour"));

        TesterDialogErreurCommand = new RelayCommand(() =>
            MessageService.Erreur("Impossible de contacter le serveur PostgreSQL sur le port 5432.", "Connexion échouée"));

        TesterDialogConfirmerCommand = new RelayCommand(() =>
        {
            var confirme = MessageService.Confirmer(
                "Voulez-vous vraiment annuler le ticket PR-20261128-0006 ?",
                "Annuler la commande",
                "Oui, annuler",
                "Conserver");

            NotificationService.Info(confirme ? "Confirmation acceptée." : "Action annulée.");
        });

        TesterToastSuccesCommand = new RelayCommand(() =>
            NotificationService.Succes("Dépôt PR-20261128-0007 enregistré (5 500 FCFA)."));

        TesterToastErreurCommand = new RelayCommand(() =>
            NotificationService.Erreur("Il reste 2 500 FCFA à régler avant le retrait."));

        TesterToastInfoCommand = new RelayCommand(() =>
            NotificationService.Info("5 commandes sont prêtes en attente de retrait."));

        BasculerChargementCommand = new RelayCommand(() =>
            ChargementActif = !ChargementActif);
    }

    public ObservableCollection<string> ModesPaiement { get; }

    public ObservableCollection<ExempleCommandeGalerie> CommandesExemple { get; }

    public string NomClient
    {
        get => _nomClient;
        set => SetProperty(ref _nomClient, value);
    }

    public string TelephoneErreur
    {
        get => _telephoneErreur;
        set => SetProperty(ref _telephoneErreur, value);
    }

    public string MotDePasse
    {
        get => _motDePasse;
        set => SetProperty(ref _motDePasse, value);
    }

    public DateTime? DatePrevue
    {
        get => _datePrevue;
        set => SetProperty(ref _datePrevue, value);
    }

    public string ModePaiementSelectionne
    {
        get => _modePaiementSelectionne;
        set => SetProperty(ref _modePaiementSelectionne, value);
    }

    public bool ModeUrgent
    {
        get => _modeUrgent;
        set => SetProperty(ref _modeUrgent, value);
    }

    public bool ChargementActif
    {
        get => _chargementActif;
        set => SetProperty(ref _chargementActif, value);
    }

    public RelayCommand TesterDialogInfoCommand { get; }
    public RelayCommand TesterDialogErreurCommand { get; }
    public RelayCommand TesterDialogConfirmerCommand { get; }
    public RelayCommand TesterToastSuccesCommand { get; }
    public RelayCommand TesterToastErreurCommand { get; }
    public RelayCommand TesterToastInfoCommand { get; }
    public RelayCommand BasculerChargementCommand { get; }
}
#endif
