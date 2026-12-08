using System.Windows;
using System.Net.Http;
using System.Windows.Threading;
using Laundrypress.App.Data;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Services;
using Laundrypress.App.Views;
using Laundrypress.App.Services.Messagerie;

namespace Laundrypress.App;

/// <summary>
/// Point d'entrée de l'application WPF.
/// Orchestre l'initialisation de la base, la configuration serveur,
/// l'authentification et l'ouverture de la fenêtre principale.
/// </summary>
public partial class App : Application
{
    private string _raisonArret = "Fermeture demandée";

    public App()
    {
        QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
        DispatcherUnhandledException += GererExceptionDispatcher;
        AppDomain.CurrentDomain.UnhandledException += GererExceptionDomaine;
        TaskScheduler.UnobservedTaskException += GererExceptionTache;
        SessionEnding += (_, _) => _raisonArret = "Fermeture de session Windows";
        Session.Changee += (_, _) =>
        {
            if (!Session.EstConnecte) BrouillonDepot.Reinitialiser();
        };
    }

    /// <summary>Brouillon unique conservé jusqu'à la fin de la session utilisateur.</summary>
    public static DepotBrouillon BrouillonDepot { get; } = new();

    /// <summary>
    /// Service de configuration (lecture/écriture de appsettings.json).
    /// </summary>
    public static ConfigService Config { get; } = new ConfigService();

    /// <summary>
    /// Fabrique de connexions PostgreSQL.
    /// </summary>
    public static DbConnectionFactory Connexions { get; } = new DbConnectionFactory(Config);

    /// <summary>
    /// Service d'authentification et de contrôle des droits d'accès.
    /// </summary>
    public static AuthService Auth { get; } = new AuthService(new UtilisateurRepository(Connexions));
    public static UtilisateurService Utilisateurs { get; } = new(new UtilisateurRepository(Connexions), new ContexteSessionUtilisateur(Auth), () => Auth.PeutAcceder(Ecrans.Utilisateurs));
    public static StatsService Stats { get; } = new(new StatsRepository(Connexions), () => Auth.PeutAcceder(Ecrans.Statistiques), new ContexteSessionUtilisateur(Auth), () => Auth.PeutVoirRecette());
    public static DonneesDemoService DonneesDemo { get; } = new(Connexions, () => Auth.PeutAcceder(Ecrans.Parametres));

    /// <summary>
    /// Service centralisé des paramètres du pressing (chargés depuis la base).
    /// </summary>
    public static IParametresService Parametres { get; } =
        new ParametresService(new ParametreRepository(Connexions), Auth);

    /// <summary>
    /// Service métier des services, types de vêtements et tarifs du pressing.
    /// </summary>
    public static TarifService Tarifs { get; } =
        new TarifService(new TarifRepository(Connexions), () => Auth.PeutAcceder(Ecrans.Tarifs));

    /// <summary>
    /// Service métier de gestion des clients et de leur historique.
    /// </summary>
    public static ClientService Clients { get; } =
        new ClientService(new ClientRepository(Connexions), () => Auth.PeutAcceder(Ecrans.Clients));

    /// <summary>
    /// Service de calcul et de consommation des points de fidélité.
    /// </summary>
    public static FideliteService Fidelite { get; } =
        new FideliteService(new ClientRepository(Connexions), Parametres);

    /// <summary>Fabrique les transactions métier partagées par les dépôts et la fidélité.</summary>
    public static IFabriqueUniteDeTravail UnitesDeTravail { get; } = new FabriqueUniteDeTravail(Connexions);

    /// <summary>
    /// Service métier de gestion des commandes et de leur cycle de vie.
    /// </summary>
    public static CommandeService Commandes { get; } = new CommandeService(
        new CommandeRepository(Connexions),
        new ClientRepository(Connexions),
        Tarifs,
        Parametres,
        new ContexteSessionUtilisateur(Auth),
        Fidelite,
        UnitesDeTravail,
        () => DateTime.Now);

    public static PaiementService Paiements { get; } = new PaiementService(
        new PaiementRepository(Connexions), new CommandeRepository(Connexions), Parametres,
        new ContexteSessionUtilisateur(Auth), () => Auth.PeutAcceder(Ecrans.Retrait));

    public static RetraitService Retraits { get; } = new RetraitService(
        new CommandeRepository(Connexions), Fidelite, UnitesDeTravail, Parametres,
        new ContexteSessionUtilisateur(Auth));

    public static RecuService Recus { get; } = new RecuService(new PaiementRepository(Connexions), Parametres,
        autorise: () => Auth.PeutVoirRecette());
    public static QrSecretService SecretQr { get; } = new(new ParametreRepository(Connexions));
    public static FactureService Factures { get; } = new(Commandes, Paiements, Parametres, SecretQr, () => Auth.PeutVoirRecette());
    public static IMessagerieWhatsAppFactory MessagerieWhatsApp { get; } = new MessagerieWhatsAppFactory(Config, new HttpClient(), Parametres);
    public static NotificationClientService NotificationsClients { get; } = new(
        new NotificationRepository(Connexions), new ClientRepository(Connexions),
        Factures, Parametres, MessagerieWhatsApp,
        () => Auth.PeutAcceder(Ecrans.Retrait) || Auth.PeutAcceder(Ecrans.Rappels),
        () => Session.UtilisateurCourant?.Id,
        obtenirDetail: Commandes.ObtenirDetailAsync,
        genererPdf: Factures.GenererPdfAsync,
        configuration: Config.ObtenirWhatsApp);

    public static CaisseService Caisse { get; } = new CaisseService(
        new PaiementRepository(Connexions), Parametres, () => Auth.PeutAcceder(Ecrans.Caisse));

    public static IncidentService Incidents { get; } = new IncidentService(
        new IncidentRepository(Connexions), new CommandeRepository(Connexions), Parametres,
        new ContexteSessionUtilisateur(Auth), () => Auth.PeutAcceder(Ecrans.Incidents));

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Journal.Info("Démarrage");

        // Mode explicite conservé sur toute la durée de vie pour éviter qu'une fenêtre
        // de dialogue, de connexion ou de déconnexion ne ferme l'application par erreur.
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        DapperConfiguration.Initialiser();

        if (!InitialiserBaseAvecReessai())
        {
            ArreterApplication("Initialisation de la base annulée");
            return;
        }

        Journal.Info("Base initialisée");
        DemarrerCycleAuthentification();
    }

    private bool InitialiserBaseAvecReessai()
    {
        while (true)
        {
            try
            {
                var initialiseur = new DatabaseInitializer(Connexions);
                Task.Run(() => initialiseur.InitialiserAsync()).GetAwaiter().GetResult();
                return true;
            }
            catch (Exception ex)
            {
                Journal.Erreur("Impossible d'initialiser la base au démarrage", ex);

                var fenetreServeur = new ConnexionBaseWindow(estDemarrage: true);
                MainWindow = fenetreServeur;

                if (fenetreServeur.ShowDialog() != true)
                    return false;
            }
        }
    }

    private void DemarrerCycleAuthentification()
    {
        while (true)
        {
            var fenetreConnexion = new LoginWindow();
            MainWindow = fenetreConnexion;
            fenetreConnexion.Loaded += (_, _) => Journal.Info("LoginWindow affichée");

            if (fenetreConnexion.ShowDialog() != true || !Session.EstConnecte)
            {
                ArreterApplication("Authentification annulée ou session absente");
                return;
            }

            Journal.Info("Connexion réussie");

            if (Session.UtilisateurCourant!.DoitChangerMotDePasse)
            {
                var fenetreChangement = new ChangerMotDePasseWindow(Session.UtilisateurCourant);
                MainWindow = fenetreChangement;

                if (fenetreChangement.ShowDialog() != true)
                {
                    Auth.Deconnecter();
                    continue;
                }
            }

            break;
        }

        // Charge les paramètres métier depuis la base avant d'ouvrir la fenêtre principale
        // afin que le nom du pressing, la devise et les règles soient immédiatement disponibles.
        Task.Run(() => Parametres.RechargerAsync()).GetAwaiter().GetResult();

        var fenetrePrincipale = new Views.MainWindow();
        MainWindow = fenetrePrincipale;
        fenetrePrincipale.Closed += (_, _) =>
        {
            if (fenetrePrincipale.EstFermeturePourDeconnexion)
                DemarrerCycleAuthentification();
            else
                ArreterApplication("Fermeture de MainWindow");
        };
        fenetrePrincipale.Show();
        Journal.Info("MainWindow affichée");
    }

    private void GererExceptionDispatcher(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Journal.Erreur("Exception WPF non gérée par le Dispatcher", e.Exception);
        var recuperable = e.Exception is not (OutOfMemoryException or StackOverflowException or AccessViolationException);
        if (recuperable)
        {
            try { MessageService.Erreur("Une erreur inattendue est survenue. Les détails ont été enregistrés dans le journal.", "Erreur de l’application"); }
            catch (Exception affichage) { Journal.Erreur("Impossible d’afficher le message d’erreur", affichage); }
            e.Handled = true;
        }
    }

    private static void GererExceptionDomaine(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
            Journal.Erreur($"Exception fatale du domaine (arrêt imminent: {e.IsTerminating})", ex);
        else
            Journal.Erreur($"Exception fatale du domaine (arrêt imminent: {e.IsTerminating}) : {e.ExceptionObject}");
    }

    private static void GererExceptionTache(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        Journal.Erreur("Exception d’une tâche non observée", e.Exception);
        e.SetObserved();
    }

    private void ArreterApplication(string raison, int code = 0)
    {
        _raisonArret = raison;
        Journal.Info($"Arrêt demandé : raison={raison}, code={code}");
        Shutdown(code);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Journal.Info($"Arrêt de l’application : raison={_raisonArret}, code={e.ApplicationExitCode}");
        base.OnExit(e);
    }
}
