using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media.Imaging;
using Laundrypress.App.Helpers;
using Laundrypress.App.Services.Scan;
using Laundrypress.App.Services;

namespace Laundrypress.App.ViewModels;

public sealed class ScanQrViewModel : ViewModelBase, IAsyncDisposable
{
    private readonly IScannerCamera _scanner;
    private readonly QrSecretService _secret;
    private readonly DecodeurQrImage _decodeur;
    private string _etat = "Recherche du QR code…";
    private BitmapSource? _image;
    private int? _cameraIndex;
    private bool _enCours;
    private bool _estValide;
    private readonly PreferencesLocales _preferences;

    public ScanQrViewModel(IScannerCamera scanner, QrSecretService secret, DecodeurQrImage? decodeur = null, PreferencesLocales? preferences = null)
    {
        _scanner = scanner; _secret = secret; _decodeur = decodeur ?? new();
        _preferences = preferences ?? new PreferencesLocales();
        Cameras = [];
        _scanner.ImageDisponible += ImageRecue;
        _scanner.ChargeDetectee += ChargeRecue;
        _scanner.ErreurDetectee += ErreurRecue;
        DemarrerCommand = new RelayCommand(async () => await DemarrerAsync());
        ChoisirCameraCommand = new RelayCommand(async p => { if (p is int i) await DemarrerCameraAsync(i); });
        Initialisation = DemarrerAsync();
    }

    public ObservableCollection<int> Cameras { get; }
    public RelayCommand DemarrerCommand { get; }
    public RelayCommand ChoisirCameraCommand { get; }
    public event EventHandler<string>? TicketValide;
    public string Etat { get => _etat; private set => SetProperty(ref _etat, value); }
    public BitmapSource? Image { get => _image; private set => SetProperty(ref _image, value); }
    public int? CameraIndex { get => _cameraIndex; private set => SetProperty(ref _cameraIndex, value); }
    public bool EnCours { get => _enCours; private set => SetProperty(ref _enCours, value); }
    public bool EstValide { get => _estValide; private set => SetProperty(ref _estValide, value); }
    public Task Initialisation { get; }

    public async Task DemarrerAsync()
    {
        try
        {
            var disponibles = await _scanner.EnumererAsync();
            Cameras.Clear(); foreach (var i in disponibles) Cameras.Add(i);
            if (Cameras.Count == 0) { Etat = "Aucune caméra détectée. Vous pouvez importer une image."; EnCours = false; return; }
            var memorisee = _preferences.LireCameraIndex();
            await DemarrerCameraAsync(memorisee is int index && Cameras.Contains(index) ? index : Cameras[0]);
        }
        catch (Exception ex) { Journal.Erreur("Énumération des caméras impossible", ex); Etat = "Autorisez l'accès à la caméra : Paramètres Windows > Confidentialité > Caméra"; }
    }

    private async Task DemarrerCameraAsync(int index)
    {
        try
        {
            await _scanner.DemarrerAsync(index);
            CameraIndex = index; _preferences.EnregistrerCameraIndex(index);
            Etat = "Recherche du QR code…"; EnCours = true;
        }
        catch (Exception ex) { Journal.Erreur("Ouverture de la caméra impossible", ex); Etat = "La caméra est utilisée par une autre application."; EnCours = false; }
    }

    public Task ChoisirCameraAsync(int index) => DemarrerCameraAsync(index);
    public Task TraiterChargeAsync(string charge) => ValiderChargeAsync(charge);

    public async Task ImporterAsync(byte[] octets)
    {
        var charge = _decodeur.Decoder(octets);
        if (charge is null) { Etat = "Aucun QR code lisible dans cette image."; return; }
        await ValiderChargeAsync(charge);
    }

    public async Task ArreterAsync() { await _scanner.ArreterAsync(); EnCours = false; }

    private void ImageRecue(BitmapSource image) => Application.Current?.Dispatcher.BeginInvoke(() => Image = image);
    private void ChargeRecue(string charge)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null) _ = ValiderChargeAsync(charge);
        else dispatcher.BeginInvoke(async () => await ValiderChargeAsync(charge));
    }
    private void ErreurRecue(string message)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null) { Etat = message; EnCours = false; }
        else dispatcher.BeginInvoke(() => { Etat = message; EnCours = false; });
    }

    private async Task ValiderChargeAsync(string charge)
    {
        var secret = await _secret.ObtenirAsync();
        if (!secret.Succes || secret.Valeur is null) { Etat = secret.Message; return; }
        var resultat = ValidationScan.Evaluer(charge, secret.Valeur);
        if (!resultat.Accepte) { Etat = resultat.Message; return; }
        Etat = "Facture reconnue."; EstValide = true;
        await Task.Delay(300);
        await _scanner.ArreterAsync();
        TicketValide?.Invoke(this, resultat.Ticket!);
    }

    public async ValueTask DisposeAsync()
    {
        _scanner.ImageDisponible -= ImageRecue;
        _scanner.ChargeDetectee -= ChargeRecue;
        _scanner.ErreurDetectee -= ErreurRecue;
        await _scanner.ArreterAsync();
        if (_scanner is IAsyncDisposable disposable) await disposable.DisposeAsync();
    }
}
