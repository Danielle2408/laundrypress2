using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media;
using Laundrypress.App.Helpers;
using Laundrypress.App.Services;
using Laundrypress.App.Views;

namespace Laundrypress.App.ViewModels;

/// <summary>
/// ViewModel de la fenêtre principale.
/// Gère les entrées du menu filtrées selon le rôle, la session affichée et le chargement.
/// </summary>
public class MainViewModel : ViewModelBase, IDisposable
{
    private readonly IParametresService _parametresService;
    private bool _estOccupe;

    public MainViewModel(IParametresService? parametresService = null)
    {
        _parametresService = parametresService ?? App.Parametres;

        EntreesMenu = new ObservableCollection<EntreeMenu>();
        ChargerEntreesMenu();

        NaviguerCommand = new RelayCommand(
            param =>
            {
                if (param is string nomEcran)
                    NavigationService.Naviguer(nomEcran);
            });
        ActualiserEcranCommand = new RelayCommand(() =>
        {
            if (!string.IsNullOrWhiteSpace(NavigationService.EcranCourant))
                NavigationService.Naviguer(NavigationService.EcranCourant);
        });
        NouveauDepotCommand = new RelayCommand(() => NavigationService.Naviguer(Ecrans.Depot));

        DeconnecterCommand = new RelayCommand(Deconnecter, () => Session.EstConnecte);
        ChangerMotDePasseCommand = new RelayCommand(ChangerMotDePasse, () => Session.EstConnecte);

        NavigationService.EcranChange += OnEcranChange;
        Session.Changee += OnSessionChangee;
        _parametresService.ParametresChanges += OnParametresChanges;
    }

    public event EventHandler? DeconnexionDemandee;

    public ObservableCollection<EntreeMenu> EntreesMenu { get; }

    public RelayCommand NaviguerCommand { get; }
    public RelayCommand ActualiserEcranCommand { get; }
    public RelayCommand NouveauDepotCommand { get; }

    public RelayCommand DeconnecterCommand { get; }
    public RelayCommand ChangerMotDePasseCommand { get; }

    public void DeconnecterDeForce()
    {
        App.Auth.Deconnecter();
        DeconnexionDemandee?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Nom commercial du pressing utilisé pour le titre de la fenêtre et le logo latéral.
    /// Mis à jour immédiatement à chaque modification des paramètres.
    /// </summary>
    public string NomPressing => _parametresService.Courants.NomPressing;

    public string UtilisateurAffiche =>
        Session.EstConnecte ? Session.UtilisateurCourant!.Nom : "Non connecté";

    public string RoleAffiche =>
        Session.EstConnecte ? Session.UtilisateurCourant!.Role.Libelle() : "Aucune session";

    public bool EstOccupe
    {
        get => _estOccupe;
        set => SetProperty(ref _estOccupe, value);
    }

    public void Dispose()
    {
        NavigationService.EcranChange -= OnEcranChange;
        Session.Changee -= OnSessionChangee;
        _parametresService.ParametresChanges -= OnParametresChanges;
    }

    private void OnParametresChanges(object? sender, EventArgs e)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is not null && !dispatcher.CheckAccess())
        {
            dispatcher.Invoke(() => OnPropertyChanged(nameof(NomPressing)));
            return;
        }

        OnPropertyChanged(nameof(NomPressing));
    }

    private void OnEcranChange(object? sender, string nomEcran)
    {
        MettreAJourEntreeActive(nomEcran);
    }

    private void OnSessionChangee(object? sender, EventArgs e)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is not null && !dispatcher.CheckAccess())
        {
            dispatcher.Invoke(RafraichirSession);
            return;
        }

        RafraichirSession();
    }

    private void Deconnecter()
    {
        if (!MessageService.Confirmer("Voulez-vous vous déconnecter ?", "Déconnexion"))
            return;

        App.Auth.Deconnecter();
        DeconnexionDemandee?.Invoke(this, EventArgs.Empty);
    }

    private void ChangerMotDePasse()
    {
        var utilisateur=Session.UtilisateurCourant;
        if(utilisateur is null) return;
        var fenetre=new ChangerMotDePasseWindow(utilisateur,changementObligatoire:false);
        if(Application.Current?.MainWindow is { IsVisible:true } principale) fenetre.Owner=principale;
        if(fenetre.ShowDialog()==true) NotificationService.Succes("Mot de passe modifié");
    }

    private void ChargerEntreesMenu()
    {
        EntreesMenu.Clear();
        var app = Application.Current;

        foreach (var ecran in Ecrans.Tous)
        {
            if (!App.Auth.PeutAcceder(ecran.Nom))
                continue;

            var icone = app?.TryFindResource(ecran.CleIcone) as Geometry;
            var entree = new EntreeMenu(ecran.Nom, ecran.Libelle, icone)
            {
                EstActif = string.Equals(ecran.Nom, NavigationService.EcranCourant, StringComparison.Ordinal)
            };
            EntreesMenu.Add(entree);
        }
    }

    private void MettreAJourEntreeActive(string nomEcran)
    {
        foreach (var entree in EntreesMenu)
            entree.EstActif = string.Equals(entree.NomEcran, nomEcran, StringComparison.Ordinal);
    }

    private void RafraichirSession()
    {
        ChargerEntreesMenu();
        OnPropertyChanged(nameof(UtilisateurAffiche));
        OnPropertyChanged(nameof(RoleAffiche));
        DeconnecterCommand.RaiseCanExecuteChanged();
        ChangerMotDePasseCommand.RaiseCanExecuteChanged();
    }
}
