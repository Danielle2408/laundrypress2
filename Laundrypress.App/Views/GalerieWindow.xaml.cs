#if DEBUG
using System.Windows;
using System.Windows.Controls;
using Dapper;
using Laundrypress.App.Data;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Services;
using Laundrypress.App.ViewModels;

namespace Laundrypress.App.Views;

/// <summary>
/// TEMPORAIRE : fenêtre de démonstration de tous les styles et composants (à supprimer avant la v1.0).
/// </summary>
public partial class GalerieWindow : Window
{
    public GalerieWindow()
    {
        InitializeComponent();
        DataContext = new GalerieViewModel();

#if DEBUG
        AjouterOutilsDonneesDemo();
        AjouterOutilComptesTest();
        AjouterOutilCommandesTest();
        AjouterOutilApercuTicket();
#endif

        Loaded += (_, _) => NotificationService.Initialiser(ZoneNotifications);
        Closed += (_, _) => NotificationService.Desinscrire(ZoneNotifications);
    }

#if DEBUG
    // TEMPORAIRE : à supprimer avant la v1.0
    private void AjouterOutilsDonneesDemo()
    {
        var charger=new Button{Style=TryFindResource("BoutonSecondaire") as Style,Content="Charger les données de démonstration",Margin=new Thickness(12,0,0,0)};
        charger.Click+=async(_,_)=>
        {
            charger.IsEnabled=false;
            try{var r=await App.DonneesDemo.ChargerAsync();NotificationService.Info(r.Succes?$"{r.Message} {r.Clients} clients, {r.Commandes} commandes.":r.Message);}
            finally{charger.IsEnabled=true;}
        };
        ZoneOutilsDebug.Children.Add(charger);
        var supprimer=new Button{Style=TryFindResource("BoutonDanger") as Style,Content="Supprimer les données de démonstration",Margin=new Thickness(12,0,0,0)};
        supprimer.Click+=async(_,_)=>
        {
            if(!MessageService.Confirmer("Supprimer uniquement les commandes [DEMO] et les clients démo orphelins ?","Données de démonstration"))return;
            supprimer.IsEnabled=false;
            try{var r=await App.DonneesDemo.SupprimerAsync();NotificationService.Info(r.Message);}
            finally{supprimer.IsEnabled=true;}
        };
        ZoneOutilsDebug.Children.Add(supprimer);
    }

    // TEMPORAIRE : à supprimer avant la v1.0
    private void AjouterOutilApercuTicket()
    {
        var bouton = new Button
        {
            Style = TryFindResource("BoutonSecondaire") as Style,
            Content = "Aperçu du ticket (dernière commande)",
            Margin = new Thickness(12, 0, 0, 0)
        };

        bouton.Click += async (_, _) =>
        {
            bouton.IsEnabled = false;
            try
            {
                var recherche = await App.Commandes.RechercherAsync(null, limite: 200);
                if (!recherche.Succes) { NotificationService.Erreur(recherche.Message); return; }
                var derniere = recherche.Commandes.OrderByDescending(c => c.DateDepot).ThenByDescending(c => c.Id).FirstOrDefault();
                if (derniere is null) { NotificationService.Info("Aucune commande n'est disponible pour l'aperçu du ticket."); return; }

                var detail = await App.Commandes.ObtenirDetailAsync(derniere.Id);
                if (!detail.Succes || detail.Valeur is null) { NotificationService.Erreur(detail.Message); return; }
                var modele = TicketService.ConstruireModele(detail.Valeur, App.Parametres.Courants);
                var apercu = new TicketApercuWindow(
                    () => TicketService.GenererFlowDocument(modele),
                    $"Aperçu du ticket — {modele.NumeroTicket}")
                { Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner };
                apercu.ShowDialog();
            }
            catch (Exception ex)
            {
                Journal.Erreur("Impossible de préparer l'aperçu du dernier ticket", ex);
                NotificationService.Erreur("Impossible de préparer l'aperçu du ticket.");
            }
            finally { bouton.IsEnabled = true; }
        };

        ZoneOutilsDebug.Children.Add(bouton);
    }

    // TEMPORAIRE : à supprimer avant la v1.0
    private void AjouterOutilComptesTest()
    {
        var bouton = new Button
        {
            Style = TryFindResource("BoutonSecondaire") as Style,
            Content = "Créer les comptes de test"
        };

        bouton.Click += async (_, _) =>
        {
            bouton.IsEnabled = false;
            try
            {
                var crees = await Task.Run(CreerComptesTestSiAbsents);
                NotificationService.Succes(
                    crees > 0
                        ? $"{crees} compte(s) de test créé(s) (caissier, operateur, ancien)."
                        : "Les comptes de test existent déjà en base.");
            }
            catch (Exception ex)
            {
                Journal.Erreur("Échec lors de la création des comptes de test", ex);
                NotificationService.Erreur("Impossible de créer les comptes de test. Vérifiez la connexion à la base.");
            }
            finally
            {
                bouton.IsEnabled = true;
            }
        };

        ZoneOutilsDebug.Children.Add(bouton);
    }

    // TEMPORAIRE : à supprimer avant la v1.0
    private static int CreerComptesTestSiAbsents()
    {
        var depot = new UtilisateurRepository(App.Connexions);
        var comptes = new[]
        {
            ("caissier",  "Caissier Test",  RoleUtilisateur.Caissier,  true),
            ("operateur", "Opérateur Test", RoleUtilisateur.Operateur, true),
            ("ancien",    "Ancien Employé", RoleUtilisateur.Operateur, false)
        };

        var crees = 0;
        foreach (var (login, nom, role, actif) in comptes)
        {
            if (depot.ObtenirParLogin(login) is not null)
                continue;

            depot.Ajouter(new Utilisateur
            {
                Nom = nom,
                Login = login,
                MotDePasseHash = MotDePasseHelper.Hacher("Test1234"),
                Role = role,
                Actif = actif,
                DoitChangerMotDePasse = false
            });
            crees++;
        }

        return crees;
    }

    // TEMPORAIRE : à supprimer avant la v1.0
    private void AjouterOutilCommandesTest()
    {
        var bouton = new Button
        {
            Style = TryFindResource("BoutonSecondaire") as Style,
            Content = "Créer des commandes de test",
            Margin = new Thickness(12, 0, 0, 0)
        };

        bouton.Click += async (_, _) =>
        {
            bouton.IsEnabled = false;
            try
            {
                await CreerCommandesTestAsync();
            }
            catch (Exception ex)
            {
                Journal.Erreur("Échec lors de la création des commandes de test", ex);
                NotificationService.Erreur("Impossible de créer les commandes de test. Vérifiez la connexion à la base.");
            }
            finally
            {
                bouton.IsEnabled = true;
            }
        };

        ZoneOutilsDebug.Children.Add(bouton);
    }

    // TEMPORAIRE : à supprimer avant la v1.0
    private static async Task CreerCommandesTestAsync()
    {
        var dejaPresentes = await Task.Run(() =>
        {
            using var connexion = App.Connexions.Creer();
            return connexion.ExecuteScalar<bool>(
                "SELECT EXISTS (SELECT 1 FROM commande WHERE remarque = '[TEST]');");
        });

        if (dejaPresentes)
        {
            NotificationService.Info("Commandes de test déjà présentes");
            return;
        }

        const string telephoneMarie = "699 00 11 22";
        var telNormalise = TelephoneHelper.Normaliser(telephoneMarie).Valeur!;

        var rechercheClient = await Task.Run(() => App.Clients.Rechercher(telNormalise, 10));
        if (!rechercheClient.Succes)
        {
            NotificationService.Erreur(rechercheClient.Message);
            return;
        }

        var marie = rechercheClient.Clients.FirstOrDefault(c => c.Telephone == telNormalise);
        if (marie is null)
        {
            var ajoutClient = await Task.Run(() => App.Clients.Ajouter(new Client
            {
                Nom = "Marie Ngono",
                Telephone = telephoneMarie
            }));

            if (!ajoutClient.Succes || ajoutClient.Client is null)
            {
                NotificationService.Erreur(ajoutClient.Message);
                return;
            }

            marie = ajoutClient.Client;
        }

        var (types, services) = await Task.Run(() => (
            App.Tarifs.ObtenirTypesVetement(),
            App.Tarifs.ObtenirServices(seulementActifs: true)));

        var idChemise = types.FirstOrDefault(t => string.Equals(t.Nom, "Chemise", StringComparison.OrdinalIgnoreCase))?.Id;
        var idCostume = types.FirstOrDefault(t => string.Equals(t.Nom, "Costume", StringComparison.OrdinalIgnoreCase))?.Id;
        var idRobe = types.FirstOrDefault(t => string.Equals(t.Nom, "Robe", StringComparison.OrdinalIgnoreCase))?.Id;
        var idLavage = services.FirstOrDefault(s => string.Equals(s.Nom, "Lavage", StringComparison.OrdinalIgnoreCase))?.Id;
        var idNettoyageSec = services.FirstOrDefault(s => string.Equals(s.Nom, "Nettoyage à sec", StringComparison.OrdinalIgnoreCase))?.Id;

        if (idChemise is null || idCostume is null || idRobe is null || idLavage is null || idNettoyageSec is null)
        {
            NotificationService.Erreur("Tarifs ou vêtements de base introuvables (Chemise, Costume, Robe, Lavage, Nettoyage à sec).");
            return;
        }

        var tickets = new List<string>();
        var definitions = new (NouvelleCommande Demande, StatutCommande[] Transitions)[]
        {
            // A) 3 Chemise en Lavage, non urgent => 1 500, statut Recu
            (new NouvelleCommande
            {
                ClientId = marie.Id,
                Urgent = false,
                Remarque = "[TEST]",
                Lignes = [new NouvelleLigne { TypeVetementId = idChemise.Value, ServiceId = idLavage.Value, Quantite = 3 }]
            }, []),

            // B) 3 Chemise en Lavage, urgent => 1 950, statut Recu
            (new NouvelleCommande
            {
                ClientId = marie.Id,
                Urgent = true,
                Remarque = "[TEST]",
                Lignes = [new NouvelleLigne { TypeVetementId = idChemise.Value, ServiceId = idLavage.Value, Quantite = 3 }]
            }, []),

            // C) 1 Costume en Nettoyage à sec + 3 Chemise en Lavage => 5 500, puis EnTraitement
            (new NouvelleCommande
            {
                ClientId = marie.Id,
                Urgent = false,
                Remarque = "[TEST]",
                Lignes =
                [
                    new NouvelleLigne { TypeVetementId = idCostume.Value, ServiceId = idNettoyageSec.Value, Quantite = 1 },
                    new NouvelleLigne { TypeVetementId = idChemise.Value, ServiceId = idLavage.Value, Quantite = 3 }
                ]
            }, [StatutCommande.EnTraitement]),

            // D) 3 Chemise en Lavage, DateDepot il y a 6 jours => EN RETARD, statut Recu
            (new NouvelleCommande
            {
                ClientId = marie.Id,
                Urgent = false,
                DateDepot = DateTime.Now.AddDays(-6),
                Remarque = "[TEST]",
                Lignes = [new NouvelleLigne { TypeVetementId = idChemise.Value, ServiceId = idLavage.Value, Quantite = 3 }]
            }, []),

            // E) 2 Robe en Nettoyage à sec => 4 000, puis EnTraitement puis Pret
            (new NouvelleCommande
            {
                ClientId = marie.Id,
                Urgent = false,
                Remarque = "[TEST]",
                Lignes = [new NouvelleLigne { TypeVetementId = idRobe.Value, ServiceId = idNettoyageSec.Value, Quantite = 2 }]
            }, [StatutCommande.EnTraitement, StatutCommande.Pret])
        };

        foreach (var (demande, transitions) in definitions)
        {
            var res = await App.Commandes.CreerAsync(demande);
            if (!res.Succes)
            {
                NotificationService.Erreur(res.Message);
                return;
            }

            foreach (var statut in transitions)
            {
                var trans = await App.Commandes.ChangerStatutAsync(res.CommandeId, statut);
                if (!trans.Succes)
                {
                    NotificationService.Erreur(trans.Message);
                    return;
                }
            }

            tickets.Add(res.NumeroTicket!);
        }

        NotificationService.Succes($"5 commandes de test créées : {string.Join(", ", tickets)}");
    }
#endif
}
#endif
