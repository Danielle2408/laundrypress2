using System.Diagnostics;
using System.Windows.Media.Imaging;
using OpenCvSharp;
using OpenCvSharp.WpfExtensions;
using Laundrypress.App.Helpers;

namespace Laundrypress.App.Services.Scan;

/// <summary>Capture et détection QR hors du thread WPF, avec libération déterministe du périphérique.</summary>
public sealed class ScannerCameraOpenCv : IScannerCamera, IAsyncDisposable
{
    private CancellationTokenSource? _annulation;
    private Task? _boucle;
    private VideoCapture? _capture;
    private readonly object _verrou = new();
    private string? _derniereCharge;
    private DateTime _derniereDetection;

    public event Action<BitmapSource>? ImageDisponible;
    public event Action<string>? ChargeDetectee;
    public event Action<string>? ErreurDetectee;

    public Task<IReadOnlyList<int>> EnumererAsync(CancellationToken annulation = default) => Task.Run<IReadOnlyList<int>>(() =>
    {
        var indices = new List<int>();
        for (var i = 0; i < 4; i++)
        {
            annulation.ThrowIfCancellationRequested();
            if (Essayer(i, VideoCaptureAPIs.DSHOW) || Essayer(i, VideoCaptureAPIs.MSMF)) indices.Add(i);
        }
        return indices;
    }, annulation);

    private static bool Essayer(int index, VideoCaptureAPIs api)
    {
        using var capture = new VideoCapture(index, api);
        return capture.IsOpened();
    }

    public async Task DemarrerAsync(int index, CancellationToken annulation = default)
    {
        await ArreterAsync().ConfigureAwait(false);
        _annulation = CancellationTokenSource.CreateLinkedTokenSource(annulation);
        _boucle = Task.Run(() => Boucler(index, _annulation.Token), _annulation.Token);
        await Task.Yield();
    }

    private void Boucler(int index, CancellationToken annulation)
    {
        var capture = new VideoCapture(index, VideoCaptureAPIs.DSHOW);
        if (!capture.IsOpened()) { capture.Dispose(); capture = new VideoCapture(index, VideoCaptureAPIs.MSMF); }
        if (!capture.IsOpened()) { capture.Dispose(); ErreurDetectee?.Invoke("La caméra est utilisée par une autre application."); return; }
        lock (_verrou) _capture = capture;
        using var detecteur = new QRCodeDetector();
        using var image = new Mat();
        using var gris = new Mat();
        using var renforcee = new Mat();
        var compteur = 0;
        try
        {
            while (!annulation.IsCancellationRequested)
            {
                var horloge = Stopwatch.StartNew();
                if (!capture.Read(image) || image.Empty()) { Thread.Sleep(66); continue; }
                var bitmap = BitmapSourceConverter.ToBitmapSource(image);
                bitmap.Freeze();
                ImageDisponible?.Invoke(bitmap);
                if (++compteur % 3 == 0)
                {
                    var charge = detecteur.DetectAndDecode(image, out _);
                    if (string.IsNullOrWhiteSpace(charge))
                    {
                        Cv2.CvtColor(image, gris, ColorConversionCodes.BGR2GRAY);
                        using var clahe = Cv2.CreateCLAHE(2.2, new Size(8, 8));
                        clahe.Apply(gris, renforcee);
                        charge = detecteur.DetectAndDecode(renforcee, out _);
                    }
                    if (!string.IsNullOrWhiteSpace(charge) && (charge != _derniereCharge || DateTime.UtcNow - _derniereDetection > TimeSpan.FromSeconds(2)))
                    {
                        _derniereCharge = charge; _derniereDetection = DateTime.UtcNow;
                        ChargeDetectee?.Invoke(charge);
                    }
                }
                var attente = 66 - (int)horloge.ElapsedMilliseconds;
                if (attente > 0) Thread.Sleep(attente);
            }
        }
        catch (Exception ex)
        {
            Journal.Erreur("La caméra de lecture QR s'est arrêtée", ex);
            ErreurDetectee?.Invoke("Autorisez l'accès à la caméra : Paramètres Windows > Confidentialité > Caméra");
        }
        finally
        {
            lock (_verrou) { if (ReferenceEquals(_capture, capture)) _capture = null; }
            capture.Release(); capture.Dispose();
        }
    }

    public async Task ArreterAsync()
    {
        var annulation = _annulation; var boucle = _boucle;
        _annulation = null; _boucle = null;
        if (annulation is null) return;
        annulation.Cancel();
        lock (_verrou) { try { _capture?.Release(); } catch (Exception ex) { Journal.Erreur("Libération de la caméra demandée", ex); } }
        if (boucle is not null) try { await boucle.ConfigureAwait(false); } catch (OperationCanceledException) { } catch (Exception ex) { Journal.Erreur("Arrêt du scanner caméra impossible", ex); }
        annulation.Dispose();
    }

    public async ValueTask DisposeAsync() => await ArreterAsync().ConfigureAwait(false);
}
