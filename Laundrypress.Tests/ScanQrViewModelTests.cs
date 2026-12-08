using System.Windows.Media.Imaging;
using Laundrypress.App.Data;
using Laundrypress.App.Helpers;
using Laundrypress.App.Services;
using Laundrypress.App.Services.Scan;
using Laundrypress.App.ViewModels;

namespace Laundrypress.Tests;

public sealed class ScanQrViewModelTests
{
    [Fact]
    public async Task AnalyseLesChargesEtLibereLaCameraApresUnQrValide()
    {
        var camera = new FauxScanner([0]);
        var tcs = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var preferences = new PreferencesLocales(Path.Combine(Path.GetTempPath(), "Laundrypress-tests", Guid.NewGuid().ToString("N"), "preferences.json"));
        await using var vm = new ScanQrViewModel(camera, new QrSecretService(new FauxDepot()), preferences: preferences);
        vm.TicketValide += (_, ticket) => tcs.TrySetResult(ticket);
        await vm.Initialisation;
        Assert.True(vm.EnCours);
        Assert.Equal(0, preferences.LireCameraIndex());

        await vm.TraiterChargeAsync("texte quelconque");
        Assert.Equal("Ce QR code n'est pas une facture Laundrypress", vm.Etat);
        var faux = QrFactureHelper.ConstruireCharge("PR-20261201-0001", 1200, "autre-cle");
        await vm.TraiterChargeAsync(faux);
        Assert.Equal("QR code non authentique : code de vérification invalide", vm.Etat);
        await vm.TraiterChargeAsync(QrFactureHelper.ConstruireCharge("PR-20261201-0001", 1200, "cle-test"));

        Assert.Equal("PR-20261201-0001", await tcs.Task.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.True(camera.Arretee);
    }

    [Fact]
    public async Task AbsenceDeCameraEstAfficheeSansException()
    {
        var camera = new FauxScanner([]);
        await using var vm = new ScanQrViewModel(camera, new QrSecretService(new FauxDepot()));
        await vm.Initialisation;
        Assert.Contains("Aucune caméra détectée", vm.Etat);
        Assert.False(vm.EnCours);
    }

    private sealed class FauxScanner(IReadOnlyList<int> cameras) : IScannerCamera
    {
        private bool _arretee;
        public event Action<string>? ChargeDetectee;
        public event Action<BitmapSource>? ImageDisponible { add { } remove { } }
        public event Action<string>? ErreurDetectee { add { } remove { } }
        public bool Arretee => _arretee;
        public Task<IReadOnlyList<int>> EnumererAsync(CancellationToken annulation = default) => Task.FromResult(cameras);
        public Task DemarrerAsync(int index, CancellationToken annulation = default) { _arretee = false; return Task.CompletedTask; }
        public Task ArreterAsync() { _arretee = true; return Task.CompletedTask; }
        public void Emettre(string charge) => ChargeDetectee?.Invoke(charge);
    }

    private sealed class FauxDepot : IParametreRepository
    {
        private readonly Dictionary<string, string> _valeurs = new() { ["secret_qr"] = "cle-test" };
        public Dictionary<string, string> ObtenirTous() => new(_valeurs);
        public string? Obtenir(string cle) => _valeurs.GetValueOrDefault(cle);
        public void Definir(string cle, string valeur) => _valeurs[cle] = valeur;
        public void DefinirPlusieurs(IDictionary<string, string> paires) { foreach (var paire in paires) _valeurs[paire.Key] = paire.Value; }
    }
}
