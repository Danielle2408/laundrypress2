using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using Laundrypress.App.Data;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Services;
using Laundrypress.App.Views;
using Laundrypress.App.ViewModels;

namespace Laundrypress.Tests;

public sealed class LoginWindowTests
{
    [Fact]
    public void ConnexionVerrouilleLeBoutonPendantLaVerificationEtOeilBasculeLeMotDePasse()
    {
        var resultat = ThreadSta.ExecuterEnStaSynchrone(() =>
        {
            WpfTestResources.Initialiser();
            using var delai = new ManualResetEventSlim(false);
            var depot = new DepotBloquant(delai);
            var chemin = Path.Combine(Path.GetTempPath(), "Laundrypress-tests", Guid.NewGuid().ToString("N"), "preferences.json");
            var vm = new LoginViewModel(new AuthService(depot), new PreferencesLocales(chemin))
            {
                Identifiant = "utilisateur-test",
                MotDePasse = "mot-de-passe-test"
            };
            var fenetre = new LoginWindow(vm);
            fenetre.Measure(new Size(960, 600));
            fenetre.Arrange(new Rect(0, 0, 960, 600));
            fenetre.UpdateLayout();
            ViderDispatcher();

            var bouton = (Button)fenetre.FindName("BoutonConnexion")!;
            vm.SeConnecterCommand.Execute(null);
            ViderDispatcher();
            var verrouille = vm.EstEnCours && !vm.SeConnecterCommand.CanExecute(null) && !bouton.IsEnabled;

            var champ = (Laundrypress.App.Controls.ChampMotDePasse)fenetre.FindName("ChampMotDePasse")!;
            var oeil = (ToggleButton)champ.FindName("BoutonOeil")!;
            oeil.IsChecked = true;
            ViderDispatcher();
            var motDePasseVisible = vm.AfficherMotDePasse && champ.AfficherMotDePasse;

            delai.Set();
            AttendreFinVerification(vm);
            return (Verrouille: verrouille, MotDePasseVisible: motDePasseVisible, BoutonReactive: vm.SeConnecterCommand.CanExecute(null));
        });

        Assert.True(resultat.Verrouille, "Le bouton doit être désactivé pendant la vérification.");
        Assert.True(resultat.MotDePasseVisible, "Le bouton œil doit révéler le mot de passe.");
        Assert.True(resultat.BoutonReactive, "Le bouton doit être réactivé après la vérification.");
    }

    private static void ViderDispatcher()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    private static void AttendreFinVerification(LoginViewModel vm)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(10) };
        timer.Tick += (_, _) => { if (!vm.EstEnCours) frame.Continue = false; };
        timer.Start();
        Dispatcher.PushFrame(frame);
        timer.Stop();
    }

    private sealed class DepotBloquant(ManualResetEventSlim delai) : IUtilisateurRepository
    {
        public Utilisateur? ObtenirParLogin(string login)
        {
            delai.Wait(TimeSpan.FromSeconds(5));
            return null;
        }
        public void MettreAJourMotDePasse(int utilisateurId, string nouveauHash, bool doitChanger) { }
        public int Ajouter(Utilisateur utilisateur) => 1;
    }
}
