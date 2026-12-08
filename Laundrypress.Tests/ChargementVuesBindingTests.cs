using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Threading;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Views;
using Laundrypress.App.Services;
using Laundrypress.App.Services.Scan;
using System.Windows.Media.Imaging;

namespace Laundrypress.Tests;

public sealed class ChargementVuesBindingTests
{
    [Fact]
    public void EcransEtFenetres_SeMesurentSansExceptionNiErreurDeLiaisonSurSta()
    {
        var erreurs = ThreadSta.ExecuterEnStaSynchrone(() =>
        {
            WpfTestResources.Initialiser();

            var listener = new ErreursBindingListener();
            var source = PresentationTraceSources.DataBindingSource;
            var niveauInitial = source.Switch.Level;
            source.Switch.Level = SourceLevels.Warning;
            source.Listeners.Add(listener);
            try
            {
                var ecrans = new List<FrameworkElement>
                {
                    new DashboardView(), new DepotView(), new CommandesView(), new RetraitView(), new CaisseView(),
                    new IncidentsView(), new ClientsView(), new TarifsView(), new StatistiquesView(), new UtilisateursView(), new RappelsView(),
                    new ParametresView(), new LoginWindow(), new ConnexionBaseWindow(),
                    new ChangerMotDePasseWindow(new Utilisateur { Id = 1, Nom = "Audit", Login = "audit", Role = RoleUtilisateur.Admin, Actif = true }),
                    new MotDePasseTemporaireWindow("audit-temporaire"),
                    new TicketApercuWindow(() => new FlowDocument(new Paragraph(new Run("Aperçu"))), "Ticket"),
                    new ApercuPhotoWindow(new BitmapImage()), new MainWindow()
                };
                ecrans.Add(new ScanQrWindow(new Laundrypress.App.ViewModels.ScanQrViewModel(new FauxScanner(), new QrSecretService(new FauxDepotParametres()))));
#if DEBUG
                ecrans.Add(new GalerieWindow());
#endif

                foreach (var ecran in ecrans)
                {
                    if (ecran is Window fenetre && fenetre.Icon is null)
                        listener.Messages.Add($"{fenetre.GetType().Name}: icône de fenêtre absente.");
                    ecran.Measure(new Size(1280, 780));
                    ecran.Arrange(new Rect(0, 0, 1280, 780));
                    ecran.UpdateLayout();
                }

                // Laisse les opérations DataBind et Background s'exécuter réellement.
                for (var i = 0; i < 8; i++)
                {
                    var frame = new DispatcherFrame();
                    Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => frame.Continue = false));
                    Dispatcher.PushFrame(frame);
                    foreach (var ecran in ecrans) ecran.UpdateLayout();
                }

                foreach (var fenetre in ecrans.OfType<Window>()) fenetre.Close();
                return listener.Messages.ToArray();
            }
            finally
            {
                source.Listeners.Remove(listener);
                source.Switch.Level = niveauInitial;
            }
        });

        Assert.True(erreurs.Length == 0, "Erreurs WPF de liaison :" + Environment.NewLine + string.Join(Environment.NewLine, erreurs));
    }

    private sealed class ErreursBindingListener : TraceListener
    {
        public List<string> Messages { get; } = [];
        public override void Write(string? message) { if (!string.IsNullOrWhiteSpace(message)) Messages.Add(message); }
        public override void WriteLine(string? message) { if (!string.IsNullOrWhiteSpace(message)) Messages.Add(message); }
    }

    private sealed class FauxScanner : IScannerCamera
    {
        public event Action<BitmapSource>? ImageDisponible { add { } remove { } }
        public event Action<string>? ChargeDetectee { add { } remove { } }
        public event Action<string>? ErreurDetectee { add { } remove { } }
        public Task<IReadOnlyList<int>> EnumererAsync(CancellationToken annulation = default) => Task.FromResult<IReadOnlyList<int>>([]);
        public Task DemarrerAsync(int index, CancellationToken annulation = default) => Task.CompletedTask;
        public Task ArreterAsync() => Task.CompletedTask;
    }

    private sealed class FauxDepotParametres : Laundrypress.App.Data.IParametreRepository
    {
        private readonly Dictionary<string, string> _valeurs = new();
        public Dictionary<string, string> ObtenirTous() => new(_valeurs);
        public string? Obtenir(string cle) => _valeurs.GetValueOrDefault(cle);
        public void Definir(string cle, string valeur) => _valeurs[cle] = valeur;
        public void DefinirPlusieurs(IDictionary<string, string> paires) { foreach (var paire in paires) _valeurs[paire.Key] = paire.Value; }
    }
}
