using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Services;

namespace Laundrypress.App.ViewModels;

/// <summary>
/// ViewModel imposant le changement du mot de passe temporaire lors de la première connexion.
/// </summary>
public class ChangerMotDePasseViewModel : ViewModelBase
{
    private readonly AuthService _authService;
    private readonly Utilisateur _utilisateur;
    private readonly bool _changementObligatoire;

    private string _motDePasseActuel = string.Empty;
    private string _nouveauMotDePasse = string.Empty;
    private string _confirmationMotDePasse = string.Empty;

    private string _erreurActuel = string.Empty;
    private string _erreurNouveau = string.Empty;
    private string _erreurConfirmation = string.Empty;
    private string _erreurGenerale = string.Empty;
    private bool _estEnCours;

    public ChangerMotDePasseViewModel(Utilisateur utilisateur, AuthService? authService = null, bool changementObligatoire = true)
    {
        _utilisateur = utilisateur ?? throw new ArgumentNullException(nameof(utilisateur));
        _authService = authService ?? App.Auth;
        _changementObligatoire = changementObligatoire;

        ValiderCommand = new RelayCommand(() => _ = ValiderAsync(), () => !EstEnCours);
        AnnulerCommand = new RelayCommand(Annuler, () => !EstEnCours);
    }

    public event Action<bool>? FermerAvecResultat;

    public string MotDePasseActuel
    {
        get => _motDePasseActuel;
        set
        {
            if (SetProperty(ref _motDePasseActuel, value))
                ErreurActuel = string.Empty;
        }
    }

    public string NouveauMotDePasse
    {
        get => _nouveauMotDePasse;
        set
        {
            if (SetProperty(ref _nouveauMotDePasse, value))
            {
                ErreurNouveau = string.Empty;
                ErreurConfirmation = string.Empty;
            }
        }
    }

    public string ConfirmationMotDePasse
    {
        get => _confirmationMotDePasse;
        set
        {
            if (SetProperty(ref _confirmationMotDePasse, value))
                ErreurConfirmation = string.Empty;
        }
    }

    public string ErreurActuel
    {
        get => _erreurActuel;
        set => SetProperty(ref _erreurActuel, value);
    }

    public string ErreurNouveau
    {
        get => _erreurNouveau;
        set => SetProperty(ref _erreurNouveau, value);
    }

    public string ErreurConfirmation
    {
        get => _erreurConfirmation;
        set => SetProperty(ref _erreurConfirmation, value);
    }

    public string ErreurGenerale
    {
        get => _erreurGenerale;
        set
        {
            if (SetProperty(ref _erreurGenerale, value))
                OnPropertyChanged(nameof(AUneErreurGenerale));
        }
    }

    public bool AUneErreurGenerale => !string.IsNullOrWhiteSpace(ErreurGenerale);

    public bool EstEnCours
    {
        get => _estEnCours;
        set
        {
            if (SetProperty(ref _estEnCours, value))
            {
                ValiderCommand.RaiseCanExecuteChanged();
                AnnulerCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public RelayCommand ValiderCommand { get; }
    public RelayCommand AnnulerCommand { get; }

    private void ReinitialiserErreurs()
    {
        ErreurActuel = string.Empty;
        ErreurNouveau = string.Empty;
        ErreurConfirmation = string.Empty;
        ErreurGenerale = string.Empty;
    }

    private async Task ValiderAsync()
    {
        ReinitialiserErreurs();

        if (!string.Equals(NouveauMotDePasse, ConfirmationMotDePasse, StringComparison.Ordinal))
        {
            ErreurConfirmation = "La confirmation ne correspond pas au nouveau mot de passe.";
            return;
        }

        EstEnCours = true;
        try
        {
            var actuel = MotDePasseActuel;
            var nouveau = NouveauMotDePasse;

            var resultat = await Task.Run(() => _authService.ChangerMotDePasse(_utilisateur, actuel, nouveau));

            if (resultat.Succes)
            {
                FermerAvecResultat?.Invoke(true);
                return;
            }

            if (resultat.Message.Contains("actuel", StringComparison.OrdinalIgnoreCase))
                ErreurActuel = resultat.Message;
            else if (resultat.Message.Contains("injoignable", StringComparison.OrdinalIgnoreCase))
                ErreurGenerale = resultat.Message;
            else
                ErreurNouveau = resultat.Message;
        }
        finally
        {
            EstEnCours = false;
        }
    }

    private void Annuler()
    {
        if (_changementObligatoire) _authService.Deconnecter();
        FermerAvecResultat?.Invoke(false);
    }
}
