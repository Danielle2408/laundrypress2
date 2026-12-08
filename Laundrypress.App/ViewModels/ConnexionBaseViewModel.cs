using System.Collections.ObjectModel;
using System.Windows;
using Npgsql;
using Laundrypress.App.Data;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Services;

namespace Laundrypress.App.ViewModels;

/// <summary>
/// ViewModel de la fenêtre de configuration et de test de la connexion PostgreSQL.
/// </summary>
public class ConnexionBaseViewModel : ViewModelBase
{
    private readonly ConfigService _configService;
    private readonly DbConnectionFactory _fabrique;
    private readonly bool _estDemarrage;

    private string _hote = "localhost";
    private string _portTexte = "5432";
    private string _baseNom = "laundrypress_db";
    private string _utilisateur = "laundrypress_user";
    private string _motDePasse = string.Empty;

    private string _erreurHote = string.Empty;
    private string _erreurPort = string.Empty;
    private string _erreurBase = string.Empty;
    private string _erreurUtilisateur = string.Empty;

    private bool _estEnTest;
    private bool _aResultatTest;
    private bool _testReussi;
    private string _messageTest = string.Empty;

    private bool _panneauAdressesVisible;
    private string _messageCopie = string.Empty;

    public ConnexionBaseViewModel(
        bool estDemarrage = false,
        ConfigService? configService = null,
        DbConnectionFactory? fabrique = null)
    {
        _estDemarrage = estDemarrage;
        _configService = configService ?? App.Config;
        _fabrique = fabrique ?? App.Connexions;

        AdressesIp = new ObservableCollection<AdresseIp>();

        var actuels = _configService.Obtenir();
        _hote = actuels.Hote;
        _portTexte = actuels.Port.ToString();
        _baseNom = actuels.Base;
        _utilisateur = actuels.Utilisateur;
        _motDePasse = actuels.MotDePasse;

        TesterCommand = new RelayCommand(() => _ = TesterConnexionAsync(), () => !EstEnTest);
        EnregistrerCommand = new RelayCommand(Enregistrer, () => !EstEnTest);
        JeSuisHoteCommand = new RelayCommand(DefinirHoteLocal, () => !EstEnTest);
        AfficherAdressesCommand = new RelayCommand(BasculerPanneauAdresses);
        CopierAdresseCommand = new RelayCommand(CopierAdresse);
        AnnulerCommand = new RelayCommand(() => FermerFenetre?.Invoke(false), () => !EstEnTest);
    }

    public event Action<bool>? FermerFenetre;

    public bool EstDemarrage => _estDemarrage;

    public string TexteBoutonAnnuler => _estDemarrage ? "Quitter" : "Annuler";

    public ObservableCollection<AdresseIp> AdressesIp { get; }

    public bool AucuneAdresseDetectee => PanneauAdressesVisible && AdressesIp.Count == 0;

    public string Hote
    {
        get => _hote;
        set
        {
            if (SetProperty(ref _hote, value))
                ErreurHote = string.Empty;
        }
    }

    public string PortTexte
    {
        get => _portTexte;
        set
        {
            if (SetProperty(ref _portTexte, value))
                ErreurPort = string.Empty;
        }
    }

    public string BaseNom
    {
        get => _baseNom;
        set
        {
            if (SetProperty(ref _baseNom, value))
                ErreurBase = string.Empty;
        }
    }

    public string Utilisateur
    {
        get => _utilisateur;
        set
        {
            if (SetProperty(ref _utilisateur, value))
                ErreurUtilisateur = string.Empty;
        }
    }

    public string MotDePasse
    {
        get => _motDePasse;
        set => SetProperty(ref _motDePasse, value);
    }

    public string ErreurHote
    {
        get => _erreurHote;
        set => SetProperty(ref _erreurHote, value);
    }

    public string ErreurPort
    {
        get => _erreurPort;
        set => SetProperty(ref _erreurPort, value);
    }

    public string ErreurBase
    {
        get => _erreurBase;
        set => SetProperty(ref _erreurBase, value);
    }

    public string ErreurUtilisateur
    {
        get => _erreurUtilisateur;
        set => SetProperty(ref _erreurUtilisateur, value);
    }

    public bool EstEnTest
    {
        get => _estEnTest;
        set
        {
            if (SetProperty(ref _estEnTest, value))
            {
                TesterCommand.RaiseCanExecuteChanged();
                EnregistrerCommand.RaiseCanExecuteChanged();
                JeSuisHoteCommand.RaiseCanExecuteChanged();
                AnnulerCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool AResultatTest
    {
        get => _aResultatTest;
        set => SetProperty(ref _aResultatTest, value);
    }

    public bool TestReussi
    {
        get => _testReussi;
        set => SetProperty(ref _testReussi, value);
    }

    public string MessageTest
    {
        get => _messageTest;
        set => SetProperty(ref _messageTest, value);
    }

    public bool PanneauAdressesVisible
    {
        get => _panneauAdressesVisible;
        set
        {
            if (SetProperty(ref _panneauAdressesVisible, value))
                OnPropertyChanged(nameof(AucuneAdresseDetectee));
        }
    }

    public string MessageCopie
    {
        get => _messageCopie;
        set => SetProperty(ref _messageCopie, value);
    }

    public RelayCommand TesterCommand { get; }
    public RelayCommand EnregistrerCommand { get; }
    public RelayCommand JeSuisHoteCommand { get; }
    public RelayCommand AfficherAdressesCommand { get; }
    public RelayCommand CopierAdresseCommand { get; }
    public RelayCommand AnnulerCommand { get; }

    private void ReinitialiserErreursChamps()
    {
        ErreurHote = string.Empty;
        ErreurPort = string.Empty;
        ErreurBase = string.Empty;
        ErreurUtilisateur = string.Empty;
    }

    private bool EssayerConstruireParametres(out ParametresConnexion parametres)
    {
        ReinitialiserErreursChamps();

        if (!int.TryParse(PortTexte?.Trim(), out var port) || port < 1 || port > 65535)
        {
            ErreurPort = "Le port doit être compris entre 1 et 65535.";
            parametres = new ParametresConnexion();
            return false;
        }

        parametres = new ParametresConnexion(
            Hote: Hote.Trim(),
            Port: port,
            Base: BaseNom.Trim(),
            Utilisateur: Utilisateur.Trim(),
            MotDePasse: MotDePasse);

        return true;
    }

    private async Task TesterConnexionAsync()
    {
        AResultatTest = false;

        if (!EssayerConstruireParametres(out var parametres))
            return;

        if (string.IsNullOrWhiteSpace(parametres.Hote))
        {
            ErreurHote = "L'hôte ne peut pas être vide.";
            return;
        }

        EstEnTest = true;
        try
        {
            var resultat = await _fabrique.TesterAsync(parametres);
            TestReussi = resultat.Succes;
            MessageTest = resultat.Message;
            AResultatTest = true;
        }
        finally
        {
            EstEnTest = false;
        }
    }

    private void Enregistrer()
    {
        if (!EssayerConstruireParametres(out var parametres))
            return;

        try
        {
            _configService.Enregistrer(parametres);

            // Vide le pool Npgsql pour que la nouvelle configuration s'applique immédiatement
            NpgsqlConnection.ClearAllPools();

            FermerFenetre?.Invoke(true);
        }
        catch (ArgumentException ex)
        {
            AttribuerErreurChamp(ex.Message);
        }
        catch (Exception ex)
        {
            Journal.Erreur("Erreur lors de l'enregistrement de la configuration serveur", ex);
            TestReussi = false;
            MessageTest = "Impossible d'enregistrer le fichier de configuration.";
            AResultatTest = true;
        }
    }

    private void AttribuerErreurChamp(string message)
    {
        if (message.Contains("hôte", StringComparison.OrdinalIgnoreCase))
            ErreurHote = message;
        else if (message.Contains("port", StringComparison.OrdinalIgnoreCase))
            ErreurPort = message;
        else if (message.Contains("base", StringComparison.OrdinalIgnoreCase))
            ErreurBase = message;
        else if (message.Contains("utilisateur", StringComparison.OrdinalIgnoreCase))
            ErreurUtilisateur = message;
        else
        {
            TestReussi = false;
            MessageTest = message;
            AResultatTest = true;
        }
    }

    private void DefinirHoteLocal()
    {
        Hote = "localhost";
        AResultatTest = false;
    }

    private void BasculerPanneauAdresses()
    {
        if (!PanneauAdressesVisible)
        {
            AdressesIp.Clear();
            foreach (var adresse in ReseauHelper.ObtenirAdressesIp())
                AdressesIp.Add(adresse);

            MessageCopie = string.Empty;
            PanneauAdressesVisible = true;
            OnPropertyChanged(nameof(AucuneAdresseDetectee));
        }
        else
        {
            PanneauAdressesVisible = false;
        }
    }

    private void CopierAdresse(object? parametre)
    {
        if (parametre is not string adresse || string.IsNullOrWhiteSpace(adresse))
            return;

        try
        {
            Clipboard.SetText(adresse);
            MessageCopie = $"Adresse {adresse} copiée dans le presse-papiers.";
        }
        catch (Exception ex)
        {
            Journal.Erreur("Impossible de copier l'adresse IP dans le presse-papiers", ex);
        }
    }
}
