using System.Data;
using System.Data.Common;
using Dapper;
using Laundrypress.App.Data;
using Laundrypress.App.Models;
using Laundrypress.App.Services;

namespace Laundrypress.Tests;

/// <summary>
/// Tests complets de CommandeService et des règles métier 4.1 à 4.4.
/// Aucune dépendance à PostgreSQL, WPF ni appsettings.json.
/// </summary>
public class CommandeServiceTests
{
    // ==================== FAUX DÉPÔTS EN MÉMOIRE ====================

    private sealed class FauxCommandeRepository : ICommandeRepository
    {
        public List<Commande> Commandes { get; } = [];
        public List<LigneCommande> Lignes { get; } = [];
        public List<HistoriqueStatut> Historiques { get; } = [];

        public Exception? ExceptionSimulee { get; set; }
        public Func<DateTime> Horloge { get; set; } = () => DateTime.Now;
        public int CollisionsTicketRestantes { get; set; }
        public int DerniereLimiteEnCours { get; private set; }
        public bool InsererDoublonPendantCollision { get; set; }
        public bool ForcerEchecChangementStatut { get; set; }
        public List<string>? JournalAppels { get; set; }
        public DbTransaction? DerniereTransactionCreation { get; private set; }

        public int NombreAppelsChangerStatut { get; private set; }
        public (int CommandeId, StatutCommande Ancien, StatutCommande Nouveau, int UtilisateurId, string? Commentaire, DateTime? DateRetrait)? DernierChangementStatut { get; private set; }

        private int _prochainId = 1;
        private int _prochainLigneId = 1;
        private int _prochainHistoriqueId = 1;

        public int Creer(
            Commande commande,
            IReadOnlyList<LigneCommande> lignes,
            int utilisateurId,
            DbTransaction? transaction = null)
        {
            JournalAppels?.Add("Creer");
            DerniereTransactionCreation = transaction;
            if (ExceptionSimulee is not null) throw ExceptionSimulee;

            if (CollisionsTicketRestantes > 0)
            {
                CollisionsTicketRestantes--;
                if (InsererDoublonPendantCollision)
                {
                    Commandes.Add(new Commande
                    {
                        Id = _prochainId++,
                        NumeroTicket = commande.NumeroTicket,
                        ClientId = commande.ClientId,
                        UtilisateurId = utilisateurId,
                        DateDepot = commande.DateDepot,
                        DatePrevue = commande.DatePrevue,
                        Statut = StatutCommande.Recu
                    });
                }

                throw new TicketDejaExistantException(commande.NumeroTicket);
            }

            if (Commandes.Any(c => c.NumeroTicket == commande.NumeroTicket))
                throw new TicketDejaExistantException(commande.NumeroTicket);

            var copie = new Commande
            {
                Id = _prochainId++,
                NumeroTicket = commande.NumeroTicket,
                ClientId = commande.ClientId,
                UtilisateurId = commande.UtilisateurId > 0 ? commande.UtilisateurId : utilisateurId,
                DateDepot = commande.DateDepot,
                DatePrevue = commande.DatePrevue,
                DateRetrait = commande.DateRetrait,
                Statut = commande.Statut,
                Urgent = commande.Urgent,
                RemisePourcent = commande.RemisePourcent,
                MontantTotal = commande.MontantTotal,
                MontantPaye = commande.MontantPaye,
                Remarque = commande.Remarque
            };
            Commandes.Add(copie);

            foreach (var ligne in lignes)
            {
                Lignes.Add(new LigneCommande
                {
                    Id = _prochainLigneId++,
                    CommandeId = copie.Id,
                    TypeVetementId = ligne.TypeVetementId,
                    ServiceId = ligne.ServiceId,
                    Quantite = ligne.Quantite,
                    PrixUnitaire = ligne.PrixUnitaire,
                    Couleur = ligne.Couleur,
                    Remarque = ligne.Remarque,
                    Photo = ligne.Photo,
                    LibellePersonnalise = ligne.LibellePersonnalise
                });
            }

            Historiques.Add(new HistoriqueStatut
            {
                Id = _prochainHistoriqueId++,
                CommandeId = copie.Id,
                AncienStatut = null,
                NouveauStatut = StatutCommande.Recu,
                DateChangement = copie.DateDepot,
                UtilisateurId = utilisateurId,
                Commentaire = null
            });

            if (transaction is TransactionFactice transactionFactice)
            {
                transactionFactice.AnnulerEcriture = () =>
                {
                    Commandes.RemoveAll(c => c.Id == copie.Id);
                    Lignes.RemoveAll(l => l.CommandeId == copie.Id);
                    Historiques.RemoveAll(h => h.CommandeId == copie.Id);
                };
            }

            return copie.Id;
        }

        public Commande? ObtenirParId(int id)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;
            return Commandes.FirstOrDefault(c => c.Id == id);
        }

        public Commande? ObtenirParTicket(string numeroTicket)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;
            var propre = numeroTicket?.Trim().ToUpperInvariant() ?? string.Empty;
            return Commandes.FirstOrDefault(c => c.NumeroTicket.Equals(propre, StringComparison.OrdinalIgnoreCase));
        }

        public List<CommandeListeItem> Rechercher(string? texte, StatutCommande? statut, bool enRetardSeulement, int limite = 200)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;

            return Commandes
                .Where(c => !statut.HasValue || c.Statut == statut.Value)
                .Where(c => !enRetardSeulement || c.EstEnRetardLe(Horloge()))
                .Where(c => string.IsNullOrWhiteSpace(texte) || c.NumeroTicket.Contains(texte.Trim(), StringComparison.OrdinalIgnoreCase))
                .OrderBy(c => c.Statut is StatutCommande.Retire or StatutCommande.Annule ? 1 : 0)
                .ThenBy(c => c.DatePrevue)
                .ThenBy(c => c.Id)
                .Take(Math.Max(1, limite))
                .Select(c => VersListeItem(c))
                .ToList();
        }

        public int CompterRecherche(string? texte, StatutCommande? statut, bool enRetardSeulement)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;
            return Rechercher(texte, statut, enRetardSeulement, int.MaxValue).Count;
        }

        public Dictionary<StatutCommande, int> CompterParStatut()
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;
            var dict = Enum.GetValues<StatutCommande>().ToDictionary(s => s, _ => 0);
            foreach (var c in Commandes)
                dict[c.Statut]++;
            return dict;
        }

        public List<LigneCommandeDetail> ObtenirLignes(int commandeId)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;
            return Lignes
                .Where(l => l.CommandeId == commandeId)
                .Select(l => new LigneCommandeDetail
                {
                    Id = l.Id,
                    CommandeId = l.CommandeId,
                    TypeVetementId = l.TypeVetementId,
                    TypeVetementNom = $"Type {l.TypeVetementId}",
                    ServiceId = l.ServiceId,
                    ServiceNom = $"Service {l.ServiceId}",
                    Quantite = l.Quantite,
                    PrixUnitaire = l.PrixUnitaire,
                    Couleur = l.Couleur,
                    Remarque = l.Remarque,
                    Photo = l.Photo
                })
                .ToList();
        }

        public List<HistoriqueStatutDetail> ObtenirHistorique(int commandeId)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;
            return Historiques
                .Where(h => h.CommandeId == commandeId)
                .OrderBy(h => h.DateChangement)
                .ThenBy(h => h.Id)
                .Select(h => new HistoriqueStatutDetail
                {
                    Id = h.Id,
                    CommandeId = h.CommandeId,
                    AncienStatut = h.AncienStatut,
                    NouveauStatut = h.NouveauStatut,
                    DateChangement = h.DateChangement,
                    UtilisateurId = h.UtilisateurId,
                    UtilisateurNom = $"Utilisateur {h.UtilisateurId}",
                    Commentaire = h.Commentaire
                })
                .ToList();
        }

        public bool ChangerStatut(
            int commandeId,
            StatutCommande ancienStatut,
            StatutCommande nouveauStatut,
            int utilisateurId,
            string? commentaire,
            DateTime? dateRetrait,
            DbTransaction? transaction = null)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;

            NombreAppelsChangerStatut++;
            DernierChangementStatut = (commandeId, ancienStatut, nouveauStatut, utilisateurId, commentaire, dateRetrait);

            if (ForcerEchecChangementStatut)
                return false;

            var commande = Commandes.FirstOrDefault(c => c.Id == commandeId && c.Statut == ancienStatut);
            if (commande is null)
                return false;

            commande.Statut = nouveauStatut;
            if (dateRetrait.HasValue)
                commande.DateRetrait = dateRetrait.Value;

            Historiques.Add(new HistoriqueStatut
            {
                Id = _prochainHistoriqueId++,
                CommandeId = commandeId,
                AncienStatut = ancienStatut,
                NouveauStatut = nouveauStatut,
                DateChangement = DateTime.Now,
                UtilisateurId = utilisateurId,
                Commentaire = commentaire
            });

            return true;
        }

        public int ObtenirDernierNumeroTicket(DateTime jour)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;
            var prefixe = $"PR-{jour:yyyyMMdd}-";
            return Commandes.Where(c => c.NumeroTicket.StartsWith(prefixe, StringComparison.Ordinal))
                .Select(c => int.TryParse(c.NumeroTicket[^4..], out var valeur) ? valeur : 0).DefaultIfEmpty(0).Max();
        }

        public List<CommandeListeItem> ObtenirEnRetard()
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;
            var maintenant = Horloge();
            return Commandes
                .Where(c => c.EstEnRetardLe(maintenant))
                .OrderBy(c => c.DatePrevue)
                .ThenBy(c => c.Id)
                .Select(VersListeItem)
                .ToList();
        }

        public List<CommandeListeItem> ObtenirEnCoursLesPlusAnciennes(int limite=5)
        {
            if(ExceptionSimulee is not null)throw ExceptionSimulee;
            DerniereLimiteEnCours=limite;
            return Commandes.Where(c=>c.Statut is StatutCommande.Recu or StatutCommande.EnTraitement or StatutCommande.Pret)
                .OrderBy(c=>c.DateDepot).ThenBy(c=>c.Id).Take(limite).Select(c=>new CommandeListeItem{Id=c.Id,NumeroTicket=c.NumeroTicket,DateDepot=c.DateDepot,DatePrevue=c.DatePrevue,Statut=c.Statut}).ToList();
        }

        private static CommandeListeItem VersListeItem(Commande c) => new()
        {
            Id = c.Id,
            NumeroTicket = c.NumeroTicket,
            ClientId = c.ClientId,
            ClientNom = $"Client {c.ClientId}",
            ClientTelephone = "+237600000000",
            DateDepot = c.DateDepot,
            DatePrevue = c.DatePrevue,
            DateRetrait = c.DateRetrait,
            Statut = c.Statut,
            Urgent = c.Urgent,
            RemisePourcent = c.RemisePourcent,
            MontantTotal = c.MontantTotal,
            MontantPaye = c.MontantPaye
        };
    }

    private sealed class FauxClientRepository : IClientRepository
    {
        public List<Client> Clients { get; } = [];
        public Exception? ExceptionSimulee { get; set; }

        public List<Client> Rechercher(string? texte, int limite = 200) => [.. Clients];
        public int CompterClients(string? texte) => Clients.Count;

        public Client? ObtenirParId(int id)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;
            return Clients.FirstOrDefault(c => c.Id == id);
        }

        public Client? ObtenirParTelephone(string telephoneNormalise) =>
            Clients.FirstOrDefault(c => c.Telephone == telephoneNormalise);

        public int Ajouter(Client client) { Clients.Add(client); return client.Id; }
        public void Modifier(Client client) { }
        public void Supprimer(int id) { }
        public int CompterCommandes(int clientId) => 0;
        public List<Commande> ObtenirHistorique(int clientId, int limite = 100) => [];
        public int AjouterPoints(int clientId, int points, DbTransaction? transaction = null) => 0;
        public int? RetirerPoints(int clientId, int points, DbTransaction? transaction = null) => 0;
    }

    private sealed class FauxTarifLecture : ITarifLecture
    {
        public Dictionary<(int ServiceId, int TypeVetementId), decimal> Tarifs { get; } = [];

        public decimal? ObtenirPrixPourDepot(int serviceId, int typeVetementId) =>
            Tarifs.TryGetValue((serviceId, typeVetementId), out var prix) ? prix : null;
    }

    private sealed class FauxParametresService : IParametresService
    {
        public ParametresPressing Courants { get; set; } = new();
        public event EventHandler? ParametresChanges { add { } remove { } }
        public Task<ResultatOperation> RechargerAsync() => Task.FromResult(new ResultatOperation(true, "OK"));
        public Task<ResultatOperation> EnregistrerAsync(ParametresPressing nouveaux) => Task.FromResult(new ResultatOperation(true, "OK"));
    }

    private sealed class FauxContexteUtilisateur : IContexteUtilisateur
    {
        public Utilisateur? UtilisateurCourant { get; set; }
    }

    private sealed class TransactionFactice : DbTransaction
    {
        public Action? AnnulerEcriture { get; set; }
        public override IsolationLevel IsolationLevel => IsolationLevel.ReadCommitted;
        protected override DbConnection? DbConnection => null;
        public override void Commit() { }
        public override void Rollback() => AnnulerEcriture?.Invoke();
    }

    private sealed class UniteFactice : IUniteDeTravail
    {
        private readonly List<string> _journal;
        private bool _terminee;
        public UniteFactice(List<string> journal) { _journal = journal; Transaction = new TransactionFactice(); }
        public DbTransaction? Transaction { get; }
        public Task CommitAsync() { _journal.Add("Commit"); _terminee = true; return Task.CompletedTask; }
        public Task RollbackAsync()
        {
            if (!_terminee) { _journal.Add("Rollback"); Transaction?.Rollback(); }
            _terminee = true; return Task.CompletedTask;
        }
        public ValueTask DisposeAsync()
        {
            if (!_terminee) { _journal.Add("Rollback"); Transaction?.Rollback(); }
            _journal.Add("Dispose"); _terminee = true;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class FabriqueUnitesFactice : IFabriqueUniteDeTravail
    {
        public List<string> JournalAppels { get; } = [];
        public int NombreDemarrages { get; private set; }
        public Task<IUniteDeTravail> DemarrerAsync()
        {
            JournalAppels.Add("Demarrer"); NombreDemarrages++;
            return Task.FromResult<IUniteDeTravail>(new UniteFactice(JournalAppels));
        }
    }

    private sealed class FauxFideliteService : IFideliteService
    {
        private readonly FauxParametresService _parametres;
        public FauxFideliteService(FauxParametresService parametres) => _parametres = parametres;
        public List<string>? JournalAppels { get; set; }
        public decimal Remise { get; set; } = 10m;
        public ResultatOperation ResultatUtilisation { get; set; } = new(true, "Points utilisés");
        public DbTransaction? DerniereTransaction { get; private set; }
        public int CalculerPoints(decimal totalCommande) => (int)(totalCommande / 1000m);
        public bool PeutUtiliserRemise(int pointsClient) => pointsClient >= _parametres.Courants.SeuilPointsRemise;
        public decimal ObtenirRemisePourcent(int pointsClient) => PeutUtiliserRemise(pointsClient) ? Remise : 0m;
        public int PointsAvantRemise(int pointsClient) => Math.Max(0, _parametres.Courants.SeuilPointsRemise - pointsClient);
        public ResultatOperation UtiliserPoints(int clientId, DbTransaction? transaction = null)
        {
            JournalAppels?.Add("UtiliserPoints"); DerniereTransaction = transaction; return ResultatUtilisation;
        }
        public ResultatPointsRetrait AjouterPointsPourRetrait(int clientId, decimal totalCommande, DbTransaction? transaction = null) =>
            new(true, "OK", CalculerPoints(totalCommande), 0);
    }

    // ==================== FIXTURE PAR DÉFAUT ====================

    private readonly FauxCommandeRepository _depot = new();
    private readonly FauxClientRepository _clientDepot = new();
    private readonly FauxTarifLecture _tarifs = new();
    private readonly FauxParametresService _parametres = new();
    private readonly FauxContexteUtilisateur _contexte = new();
    private readonly FabriqueUnitesFactice _unites = new();
    private readonly FauxFideliteService _fidelite;
    private DateTime _horloge = new(2026, 11, 24, 14, 30, 0);

    public CommandeServiceTests()
    {
        _fidelite = new FauxFideliteService(_parametres) { JournalAppels = _unites.JournalAppels };
        _depot.JournalAppels = _unites.JournalAppels;
    }

    private CommandeService CreerService()
    {
        _depot.Horloge = () => _horloge;
        return new CommandeService(
            _depot,
            _clientDepot,
            _tarifs,
            _parametres,
            _contexte,
            _fidelite,
            _unites,
            () => _horloge);
    }

    private void ConfigurerContexteNominal()
    {
        _contexte.UtilisateurCourant = new Utilisateur
        {
            Id = 10,
            Nom = "Admin Test",
            Login = "admin",
            Role = RoleUtilisateur.Admin,
            Actif = true
        };
        _clientDepot.Clients.Add(new Client
        {
            Id = 1,
            Nom = "Marie Ngono",
            Telephone = "+237699001122"
        });
        _tarifs.Tarifs[(1, 1)] = 500m;  // Lavage / Chemise
        _tarifs.Tarifs[(3, 4)] = 4000m; // Nettoyage à sec / Costume
    }

    // ==================== CALCULER DETAIL (RÈGLE 4.2) ====================

    [Fact]
    public void CalculerDetail_CasNominalEtArrondis_ConformesRegle42()
    {
        var service = CreerService();

        // 3 x 500 = 1500
        var normal = service.CalculerDetail([(3, 500m)], urgent: false, remisePourcent: 0m);
        Assert.Equal(1500m, normal.Brut);
        Assert.Equal(1500m, normal.Total);

        // 3 x 500 urgent (30 %) = 1950
        var urgent = service.CalculerDetail([(3, 500m)], urgent: true, remisePourcent: 0m);
        Assert.Equal(1500m, urgent.Brut);
        Assert.Equal(1950m, urgent.Total);

        // Urgent + remise 10 % = 1755
        var urgentRemise = service.CalculerDetail([(3, 500m)], urgent: true, remisePourcent: 10m);
        Assert.Equal(1500m, urgentRemise.Brut);
        Assert.Equal(1755m, urgentRemise.Total);

        // Remise 10 % seule = 1350
        var remiseSeule = service.CalculerDetail([(3, 500m)], urgent: false, remisePourcent: 10m);
        Assert.Equal(1500m, remiseSeule.Brut);
        Assert.Equal(1350m, remiseSeule.Total);

        // 3 x 333 urgent = 999 * 1.30 = 1298.7 => arrondi à 1299
        var arrondiUrgent = service.CalculerDetail([(3, 333m)], urgent: true, remisePourcent: 0m);
        Assert.Equal(999m, arrondiUrgent.Brut);
        Assert.Equal(1299m, arrondiUrgent.Total);

        // Brut 25 remise 10 % = 22.5 => 23 (arrondi commercial AwayFromZero, pas 22 bancaire)
        var arrondiCommercial = service.CalculerDetail([(1, 25m)], urgent: false, remisePourcent: 10m);
        Assert.Equal(25m, arrondiCommercial.Brut);
        Assert.Equal(23m, arrondiCommercial.Total);

        // Aucune ligne => 0
        var vide = service.CalculerDetail([], urgent: true, remisePourcent: 10m);
        Assert.Equal(0m, vide.Brut);
        Assert.Equal(0m, vide.Total);
    }

    [Fact]
    public void CalculerDetail_SupplementPersonnalise50Pourcent_Respecte()
    {
        _parametres.Courants.SupplementUrgencePourcent = 50;
        var service = CreerService();

        var resultat = service.CalculerDetail([(3, 500m)], urgent: true, remisePourcent: 0m);

        Assert.Equal(1500m, resultat.Brut);
        Assert.Equal(2250m, resultat.Total);
    }

    [Fact]
    public void CalculerDetail_ScenariosDeDepot_RespectentLesReglesDePrixEtFidelite()
    {
        var service = CreerService();
        var lignes = new[] { (3, 500m), (1, 4000m) };
        Assert.Equal(5500m, service.CalculerDetail(lignes, urgent: false, remisePourcent: 0).Total);
        Assert.Equal(7150m, service.CalculerDetail(lignes, urgent: true, remisePourcent: 0).Total);
        Assert.Equal(4950m, service.CalculerDetail(lignes, urgent: false, remisePourcent: 10).Total);
        Assert.Equal(6435m, service.CalculerDetail(lignes, urgent: true, remisePourcent: 10).Total);
    }

    // ==================== CALCULER DATE PREVUE (RÈGLE 4.3) ====================

    [Fact]
    public void CalculerDatePrevue_StandardUrgentDelaisPersonnalisesEtMinuit()
    {
        var service = CreerService();
        var depot = new DateTime(2026, 11, 24, 14, 30, 0);

        Assert.Equal(new DateTime(2026, 11, 27, 23, 59, 59), service.CalculerDatePrevue(depot, urgent: false));
        Assert.Equal(new DateTime(2026, 11, 25, 23, 59, 59), service.CalculerDatePrevue(depot, urgent: true));

        // Un dépôt juste avant minuit donne exactement la même échéance qu'un dépôt le matin
        var matin = new DateTime(2026, 11, 24, 7, 15, 0);
        var avantMinuit = new DateTime(2026, 11, 24, 23, 58, 0);
        Assert.Equal(
            service.CalculerDatePrevue(matin, urgent: false),
            service.CalculerDatePrevue(avantMinuit, urgent: false));

        // Délais personnalisés lus dynamiquement dans IParametresService
        _parametres.Courants.DelaiStandardJours = 5;
        _parametres.Courants.DelaiUrgenceJours = 2;
        Assert.Equal(new DateTime(2026, 11, 29, 23, 59, 59), service.CalculerDatePrevue(depot, urgent: false));
        Assert.Equal(new DateTime(2026, 11, 26, 23, 59, 59), service.CalculerDatePrevue(depot, urgent: true));
    }

    // ==================== TRANSITION AUTORISÉE : TABLE COMPLÈTE 5x5x3 ====================

    public static IEnumerable<object[]> ToutesLesTransitions75Cas()
    {
        foreach (var ancien in Enum.GetValues<StatutCommande>())
        {
            foreach (var nouveau in Enum.GetValues<StatutCommande>())
            {
                foreach (var role in Enum.GetValues<RoleUtilisateur>())
                {
                    var attendu = (ancien, nouveau, role) switch
                    {
                        (StatutCommande.Recu, StatutCommande.EnTraitement, _) => true,
                        (StatutCommande.EnTraitement, StatutCommande.Pret, _) => true,

                        (StatutCommande.Pret, StatutCommande.Retire, RoleUtilisateur.Admin or RoleUtilisateur.Caissier) => true,

                        (StatutCommande.Recu, StatutCommande.Annule, RoleUtilisateur.Admin or RoleUtilisateur.Caissier) => true,
                        (StatutCommande.EnTraitement, StatutCommande.Annule, RoleUtilisateur.Admin or RoleUtilisateur.Caissier) => true,
                        (StatutCommande.Pret, StatutCommande.Annule, RoleUtilisateur.Admin or RoleUtilisateur.Caissier) => true,

                        // Relavage
                        (StatutCommande.Pret, StatutCommande.EnTraitement, RoleUtilisateur.Admin) => true,

                        _ => false
                    };

                    yield return [ancien, nouveau, role, attendu];
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(ToutesLesTransitions75Cas))]
    public void TransitionAutorisee_MatriceComplete5x5x3(
        StatutCommande ancien,
        StatutCommande nouveau,
        RoleUtilisateur role,
        bool attendu)
    {
        Assert.Equal(attendu, CommandeService.TransitionAutorisee(ancien, nouveau, role));
    }

    // ==================== GÉNÉRATION NUMÉRO DE TICKET (RÈGLE 4.1) ====================

    [Theory]
    [InlineData(0, "PR-20261124-0001")]
    [InlineData(6, "PR-20261124-0007")]
    [InlineData(12, "PR-20261124-0013")]
    public async Task GenererNumeroTicketAsync_FormatConformesAuComptageDuJour(int dejaCrees, string attendu)
    {
        var jour = new DateTime(2026, 11, 24, 9, 0, 0);
        for (var i = 1; i <= dejaCrees; i++)
        {
            _depot.Commandes.Add(new Commande
            {
                Id = i,
                NumeroTicket = $"PR-20261124-{i:D4}",
                DateDepot = jour,
                DatePrevue = jour.AddDays(3)
            });
        }

        // Une commande d'un autre jour ne doit pas influencer le compteur du 24/11
        _depot.Commandes.Add(new Commande
        {
            Id = 999,
            NumeroTicket = "PR-20261123-0001",
            DateDepot = jour.AddDays(-1),
            DatePrevue = jour.AddDays(2)
        });

        var service = CreerService();
        var ticket = await service.GenererNumeroTicketAsync(jour);

        Assert.Equal(attendu, ticket);
    }

    [Fact]
    public async Task GenererNumeroTicketAsync_UtiliseLeSuffixeMaximumMalgreUnTrou()
    {
        var jour=new DateTime(2026,11,24);
        _depot.Commandes.AddRange([new Commande{Id=1,NumeroTicket="PR-20261124-0001"},new Commande{Id=3,NumeroTicket="PR-20261124-0003"}]);
        Assert.Equal("PR-20261124-0004",await CreerService().GenererNumeroTicketAsync(jour));
    }

    [Fact]
    public async Task ObtenirEnCoursLesPlusAnciennes_ExigeUneSessionEtTransmetLaLimite()
    {
        _contexte.UtilisateurCourant=null;
        Assert.False((await CreerService().ObtenirEnCoursLesPlusAnciennesAsync(2)).Succes);
        ConfigurerContexteNominal();
        var resultat=await CreerService().ObtenirEnCoursLesPlusAnciennesAsync(2);
        Assert.True(resultat.Succes);Assert.Equal(2,_depot.DerniereLimiteEnCours);
        _depot.ExceptionSimulee=new IOException();
        Assert.False((await CreerService().ObtenirEnCoursLesPlusAnciennesAsync(3)).Succes);
    }

    // ==================== CRÉATION DE COMMANDE ====================

    [Fact]
    public async Task CreerAsync_Nominal_CreeCommandeLignesEtHistoriqueInitial()
    {
        ConfigurerContexteNominal();
        var service = CreerService();

        var res = await service.CreerAsync(new NouvelleCommande
        {
            ClientId = 1,
            Urgent = false,
            RemisePourcent = 0m,
            Remarque = "  Attention col fragile  ",
            Lignes =
            [
                new NouvelleLigne
                {
                    TypeVetementId = 1,
                    ServiceId = 1,
                    Quantite = 3,
                    Couleur = " Blanc ",
                    Remarque = " Tache café "
                }
            ]
        });

        Assert.True(res.Succes);
        Assert.Equal("PR-20261124-0001", res.NumeroTicket);
        Assert.Equal(1500m, res.MontantTotal);
        Assert.Equal(new DateTime(2026, 11, 27, 23, 59, 59), res.DatePrevue);

        var commande = Assert.Single(_depot.Commandes);
        Assert.Equal(StatutCommande.Recu, commande.Statut);
        Assert.Equal(1500m, commande.MontantTotal);
        Assert.Equal("Attention col fragile", commande.Remarque);

        var ligne = Assert.Single(_depot.Lignes);
        Assert.Equal(500m, ligne.PrixUnitaire);
        Assert.Equal("Blanc", ligne.Couleur);
        Assert.Equal("Tache café", ligne.Remarque);

        var hist = Assert.Single(_depot.Historiques);
        Assert.Equal(commande.Id, hist.CommandeId);
        Assert.Null(hist.AncienStatut);
        Assert.Equal(StatutCommande.Recu, hist.NouveauStatut);
        Assert.Equal(10, hist.UtilisateurId);
    }

    [Fact]
    public async Task CreerAsync_AcceptePlusieursArticlesEtConserveLeLibelleAutre()
    {
        ConfigurerContexteNominal(); _tarifs.Tarifs[(1,9)]=700m;
        var resultat=await CreerService().CreerAsync(new NouvelleCommande
        {
            ClientId=1,
            Lignes=[new NouvelleLigne{TypeVetementId=1,ServiceId=1,Quantite=2},new NouvelleLigne{TypeVetementId=9,ServiceId=1,Quantite=1,LibellePersonnalise="Robe de soirée"}]
        });
        Assert.True(resultat.Succes); Assert.Equal(2,_depot.Lignes.Count); Assert.Equal(1700m,resultat.MontantTotal);
        Assert.Equal("Robe de soirée",_depot.Lignes[1].LibellePersonnalise);
    }

    [Fact]
    public async Task CreerAsync_RemiseFidelite_ConsommeDansLaMemeUniteApresCreation()
    {
        ConfigurerContexteNominal();
        _clientDepot.Clients[0].PointsFidelite = 60;
        var service = CreerService();

        var resultat = await service.CreerAsync(new NouvelleCommande
        {
            ClientId = 1,
            UtiliserPointsFidelite = true,
            RemisePourcent = 75m, // Le pourcentage envoyé par l'interface ne fait pas autorité.
            Lignes =
            [
                new NouvelleLigne { TypeVetementId = 4, ServiceId = 3, Quantite = 1 },
                new NouvelleLigne { TypeVetementId = 1, ServiceId = 1, Quantite = 3 }
            ]
        });

        Assert.True(resultat.Succes);
        Assert.Equal(4950m, resultat.MontantTotal);
        Assert.Equal(10m, Assert.Single(_depot.Commandes).RemisePourcent);
        Assert.Equal(["Demarrer", "Creer", "UtiliserPoints", "Commit"], _unites.JournalAppels.Take(4));
        Assert.Same(_depot.DerniereTransactionCreation, _fidelite.DerniereTransaction);
    }

    [Fact]
    public async Task CreerAsync_PointsInsuffisants_RefuseAvantTouteEcriture()
    {
        ConfigurerContexteNominal();
        _clientDepot.Clients[0].PointsFidelite = 49;
        var resultat = await CreerService().CreerAsync(new NouvelleCommande
        {
            ClientId = 1, UtiliserPointsFidelite = true,
            Lignes = [new NouvelleLigne { TypeVetementId = 1, ServiceId = 1, Quantite = 3 }]
        });

        Assert.False(resultat.Succes);
        Assert.Equal("Ce client n'a pas assez de points pour la remise de fidélité", resultat.Message);
        Assert.Empty(_depot.Commandes);
        Assert.Empty(_unites.JournalAppels);
    }

    [Fact]
    public async Task CreerAsync_EchecConsommationPoints_RollbackLaCommande()
    {
        ConfigurerContexteNominal();
        _clientDepot.Clients[0].PointsFidelite = 60;
        _fidelite.ResultatUtilisation = new ResultatOperation(false, "Solde insuffisant");
        var resultat = await CreerService().CreerAsync(new NouvelleCommande
        {
            ClientId = 1, UtiliserPointsFidelite = true,
            Lignes = [new NouvelleLigne { TypeVetementId = 1, ServiceId = 1, Quantite = 3 }]
        });

        Assert.False(resultat.Succes);
        Assert.Equal("Solde insuffisant", resultat.Message);
        Assert.Contains("Rollback", _unites.JournalAppels);
        Assert.DoesNotContain("Commit", _unites.JournalAppels);
        Assert.Empty(_depot.Commandes);
        Assert.Empty(_depot.Lignes);
    }

    [Fact]
    public async Task CreerAsync_RemiseManuelle_ReserveeAuRoleAdmin()
    {
        ConfigurerContexteNominal();
        var demande = new NouvelleCommande
        {
            ClientId = 1, RemisePourcent = 10m,
            Lignes = [new NouvelleLigne { TypeVetementId = 1, ServiceId = 1, Quantite = 3 }]
        };
        _contexte.UtilisateurCourant!.Role = RoleUtilisateur.Caissier;
        var refus = await CreerService().CreerAsync(demande);
        Assert.False(refus.Succes);
        Assert.Equal("La remise manuelle est réservée à l'administrateur", refus.Message);
        Assert.Empty(_depot.Commandes);

        _contexte.UtilisateurCourant.Role = RoleUtilisateur.Admin;
        var accepte = await CreerService().CreerAsync(demande);
        Assert.True(accepte.Succes);
        Assert.Equal(1350m, accepte.MontantTotal);
    }

    [Fact]
    public async Task CreerAsync_CollisionTicket_AbandonnePuisRecreeUneUnite()
    {
        ConfigurerContexteNominal();
        _depot.CollisionsTicketRestantes = 1;
        _depot.InsererDoublonPendantCollision = true;
        var resultat = await CreerService().CreerAsync(new NouvelleCommande
        {
            ClientId = 1, Lignes = [new NouvelleLigne { TypeVetementId = 1, ServiceId = 1, Quantite = 3 }]
        });

        Assert.True(resultat.Succes);
        Assert.Equal("PR-20261124-0002", resultat.NumeroTicket);
        Assert.Equal(2, _unites.NombreDemarrages);
        Assert.Equal(2, _unites.JournalAppels.Count(c => c == "Rollback" || c == "Commit"));
        Assert.Equal("Rollback", _unites.JournalAppels[2]);
        Assert.Equal("Demarrer", _unites.JournalAppels[4]);
    }

    [Fact]
    public async Task CreerAsync_CinqCollisions_CinqUnitesEtEchecPropre()
    {
        ConfigurerContexteNominal();
        _depot.CollisionsTicketRestantes = 5;
        _depot.InsererDoublonPendantCollision = true;
        var resultat = await CreerService().CreerAsync(new NouvelleCommande
        {
            ClientId = 1, Lignes = [new NouvelleLigne { TypeVetementId = 1, ServiceId = 1, Quantite = 3 }]
        });

        Assert.False(resultat.Succes);
        Assert.Equal(5, _unites.NombreDemarrages);
        Assert.Equal(5, _unites.JournalAppels.Count(c => c == "Rollback"));
        Assert.DoesNotContain("Commit", _unites.JournalAppels);
    }

    [Fact]
    public async Task CreerAsync_PrixFalsifie_IgnorePrixInterfaceEtCopieVraiTarif()
    {
        ConfigurerContexteNominal();
        var service = CreerService();

        var res = await service.CreerAsync(new NouvelleCommande
        {
            ClientId = 1,
            Lignes =
            [
                new NouvelleLigne
                {
                    TypeVetementId = 1,
                    ServiceId = 1,
                    Quantite = 3,
                    PrixUnitaire = 1m // Prix falsifié envoyé par une interface compromise
                }
            ]
        });

        Assert.True(res.Succes);
        Assert.Equal(1500m, res.MontantTotal);

        var ligneEnregistree = Assert.Single(_depot.Lignes);
        Assert.Equal(500m, ligneEnregistree.PrixUnitaire);
    }

    [Fact]
    public async Task CreerAsync_ServiceNonPropose_EchoueAvecMessageClair()
    {
        ConfigurerContexteNominal();
        var service = CreerService();

        var res = await service.CreerAsync(new NouvelleCommande
        {
            ClientId = 1,
            Lignes = [new NouvelleLigne { TypeVetementId = 99, ServiceId = 1, Quantite = 1 }]
        });

        Assert.False(res.Succes);
        Assert.Equal("Ce service n'est pas proposé pour ce vêtement", res.Message);
        Assert.Empty(_depot.Commandes);
    }

    [Fact]
    public async Task CreerAsync_PersonneConnecte_Refuse()
    {
        ConfigurerContexteNominal();
        _contexte.UtilisateurCourant = null;
        var service = CreerService();

        var res = await service.CreerAsync(new NouvelleCommande
        {
            ClientId = 1,
            Lignes = [new NouvelleLigne { TypeVetementId = 1, ServiceId = 1, Quantite = 1 }]
        });

        Assert.False(res.Succes);
        Assert.Empty(_depot.Commandes);
    }

    [Fact]
    public async Task CreerAsync_AucuneLigne_Refuse()
    {
        ConfigurerContexteNominal();
        var service = CreerService();

        var res = await service.CreerAsync(new NouvelleCommande { ClientId = 1, Lignes = [] });

        Assert.False(res.Succes);
        Assert.Empty(_depot.Commandes);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    [InlineData(1000)]
    public async Task CreerAsync_QuantiteInvalide_Refuse(int quantite)
    {
        ConfigurerContexteNominal();
        var service = CreerService();

        var res = await service.CreerAsync(new NouvelleCommande
        {
            ClientId = 1,
            Lignes = [new NouvelleLigne { TypeVetementId = 1, ServiceId = 1, Quantite = quantite }]
        });

        Assert.False(res.Succes);
        Assert.Empty(_depot.Commandes);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public async Task CreerAsync_RemiseInvalide_Refuse(decimal remise)
    {
        ConfigurerContexteNominal();
        var service = CreerService();

        var res = await service.CreerAsync(new NouvelleCommande
        {
            ClientId = 1,
            RemisePourcent = remise,
            Lignes = [new NouvelleLigne { TypeVetementId = 1, ServiceId = 1, Quantite = 1 }]
        });

        Assert.False(res.Succes);
        Assert.Empty(_depot.Commandes);
    }

    [Fact]
    public async Task CreerAsync_ClientInexistant_Refuse()
    {
        ConfigurerContexteNominal();
        var service = CreerService();

        var res = await service.CreerAsync(new NouvelleCommande
        {
            ClientId = 999,
            Lignes = [new NouvelleLigne { TypeVetementId = 1, ServiceId = 1, Quantite = 1 }]
        });

        Assert.False(res.Succes);
        Assert.Empty(_depot.Commandes);
    }

    [Fact]
    public async Task CreerAsync_CollisionTicketUneFois_RecalculeNumeroEtReussit()
    {
        ConfigurerContexteNominal();
        _depot.CollisionsTicketRestantes = 1;
        _depot.InsererDoublonPendantCollision = true;
        var service = CreerService();

        var res = await service.CreerAsync(new NouvelleCommande
        {
            ClientId = 1,
            Lignes = [new NouvelleLigne { TypeVetementId = 1, ServiceId = 1, Quantite = 3 }]
        });

        Assert.True(res.Succes);
        Assert.Equal("PR-20261124-0002", res.NumeroTicket);
    }

    [Fact]
    public async Task CreerAsync_CinqCollisionsDeSuite_EchecPropreSansException()
    {
        ConfigurerContexteNominal();
        _depot.CollisionsTicketRestantes = 5;
        _depot.InsererDoublonPendantCollision = true;
        var service = CreerService();

        var res = await service.CreerAsync(new NouvelleCommande
        {
            ClientId = 1,
            Lignes = [new NouvelleLigne { TypeVetementId = 1, ServiceId = 1, Quantite = 3 }]
        });

        Assert.False(res.Succes);
        Assert.False(string.IsNullOrWhiteSpace(res.Message));
    }

    [Fact]
    public async Task CreerAsync_DateDepotImposee_RespecteePourDateTicketEtEcheance()
    {
        ConfigurerContexteNominal();
        var dateImposee = new DateTime(2026, 11, 18, 10, 0, 0);
        var service = CreerService();

        var res = await service.CreerAsync(new NouvelleCommande
        {
            ClientId = 1,
            DateDepot = dateImposee,
            Lignes = [new NouvelleLigne { TypeVetementId = 1, ServiceId = 1, Quantite = 3 }]
        });

        Assert.True(res.Succes);
        Assert.Equal("PR-20261118-0001", res.NumeroTicket);
        Assert.Equal(new DateTime(2026, 11, 21, 23, 59, 59), res.DatePrevue);
        Assert.Equal(dateImposee, _depot.Commandes[0].DateDepot);
    }

    [Fact]
    public async Task CreerAsync_ExceptionDepot_EchecPropreMessageBaseInjoignable()
    {
        ConfigurerContexteNominal();
        _depot.ExceptionSimulee = new InvalidOperationException("Serveur coupé");
        var service = CreerService();

        var res = await service.CreerAsync(new NouvelleCommande
        {
            ClientId = 1,
            Lignes = [new NouvelleLigne { TypeVetementId = 1, ServiceId = 1, Quantite = 3 }]
        });

        Assert.False(res.Succes);
        Assert.Contains("Une erreur est survenue", res.Message);
    }

    // ==================== CHANGEMENT DE STATUT ====================

    private Commande AjouterCommandeDansDepot(
        StatutCommande statut = StatutCommande.Recu,
        decimal montantTotal = 1500m,
        decimal montantPaye = 0m)
    {
        var cmd = new Commande
        {
            Id = _depot.Commandes.Count + 1,
            NumeroTicket = $"PR-20261124-{_depot.Commandes.Count + 1:D4}",
            ClientId = 1,
            UtilisateurId = 10,
            DateDepot = _horloge,
            DatePrevue = _horloge.AddDays(3),
            Statut = statut,
            MontantTotal = montantTotal,
            MontantPaye = montantPaye
        };
        _depot.Commandes.Add(cmd);
        return cmd;
    }

    [Fact]
    public async Task ChangerStatutAsync_RecuVersEnTraitement_EnregistreAvecBonsParametres()
    {
        ConfigurerContexteNominal();
        _contexte.UtilisateurCourant!.Role = RoleUtilisateur.Operateur;
        var cmd = AjouterCommandeDansDepot(StatutCommande.Recu);
        var service = CreerService();

        var res = await service.ChangerStatutAsync(cmd.Id, StatutCommande.EnTraitement, "  Pris en charge  ");

        Assert.True(res.Succes);
        Assert.Equal(StatutCommande.EnTraitement, _depot.Commandes[0].Statut);
        Assert.NotNull(_depot.DernierChangementStatut);
        Assert.Equal((cmd.Id, StatutCommande.Recu, StatutCommande.EnTraitement, 10, "Pris en charge", (DateTime?)null),
            _depot.DernierChangementStatut.Value);
    }

    [Fact]
    public async Task ChangerStatutAsync_RecuVersPret_Refuse()
    {
        ConfigurerContexteNominal();
        var cmd = AjouterCommandeDansDepot(StatutCommande.Recu);
        var service = CreerService();

        var res = await service.ChangerStatutAsync(cmd.Id, StatutCommande.Pret);

        Assert.False(res.Succes);
        Assert.Equal(0, _depot.NombreAppelsChangerStatut);
    }

    [Theory]
    [InlineData(StatutCommande.Recu, RoleUtilisateur.Admin)]
    [InlineData(StatutCommande.EnTraitement, RoleUtilisateur.Caissier)]
    [InlineData(StatutCommande.Pret, RoleUtilisateur.Admin)]
    [InlineData(StatutCommande.Pret, RoleUtilisateur.Caissier)]
    [InlineData(StatutCommande.Pret, RoleUtilisateur.Operateur)]
    public async Task ChangerStatutAsync_ToutPassageVersRetire_RefuseAvecMessageRetrait(
        StatutCommande statutInitial,
        RoleUtilisateur role)
    {
        ConfigurerContexteNominal();
        _contexte.UtilisateurCourant!.Role = role;
        var cmd = AjouterCommandeDansDepot(statutInitial);
        var service = CreerService();

        var res = await service.ChangerStatutAsync(cmd.Id, StatutCommande.Retire);

        Assert.False(res.Succes);
        Assert.Equal("Le retrait se fait depuis l'écran Retrait", res.Message);
        Assert.Equal(0, _depot.NombreAppelsChangerStatut);
    }

    [Fact]
    public async Task ChangerStatutAsync_OperateurPourPretVersRetire_Refuse()
    {
        ConfigurerContexteNominal();
        _contexte.UtilisateurCourant!.Role = RoleUtilisateur.Operateur;
        var cmd = AjouterCommandeDansDepot(StatutCommande.Pret);
        var service = CreerService();

        var res = await service.ChangerStatutAsync(cmd.Id, StatutCommande.Retire);

        Assert.False(res.Succes);
        Assert.Equal(StatutCommande.Pret, cmd.Statut);
    }

    [Fact]
    public async Task ChangerStatutAsync_Relavage_AcceptePourAdminAvecCommentaireRefusePourCaissier()
    {
        ConfigurerContexteNominal();
        var cmd = AjouterCommandeDansDepot(StatutCommande.Pret);
        var service = CreerService();

        _contexte.UtilisateurCourant!.Role = RoleUtilisateur.Caissier;
        var resCaissier = await service.ChangerStatutAsync(cmd.Id, StatutCommande.EnTraitement, "Tache restante");
        Assert.False(resCaissier.Succes);
        Assert.Equal(0, _depot.NombreAppelsChangerStatut);

        _contexte.UtilisateurCourant!.Role = RoleUtilisateur.Admin;
        var resAdmin = await service.ChangerStatutAsync(cmd.Id, StatutCommande.EnTraitement, "  Tache restante sur col  ");
        Assert.True(resAdmin.Succes);
        Assert.Equal(StatutCommande.EnTraitement, cmd.Statut);
        Assert.Equal("Tache restante sur col", _depot.DernierChangementStatut!.Value.Commentaire);
    }

    [Fact]
    public async Task ChangerStatutAsync_ConflitConcurrent_MessageActualisationEtAucunHistorique()
    {
        ConfigurerContexteNominal();
        var cmd = AjouterCommandeDansDepot(StatutCommande.Recu);
        _depot.ForcerEchecChangementStatut = true;
        var service = CreerService();

        var res = await service.ChangerStatutAsync(cmd.Id, StatutCommande.EnTraitement);

        Assert.False(res.Succes);
        Assert.Contains("modifiée par quelqu'un d'autre", res.Message);
        Assert.Empty(_depot.Historiques);
    }

    [Fact]
    public async Task ChangerStatutAsync_CommandeIntrouvableOuNonConnecteOuExceptionDepot()
    {
        ConfigurerContexteNominal();
        var service = CreerService();

        // Commande introuvable
        var resInconnue = await service.ChangerStatutAsync(999, StatutCommande.EnTraitement);
        Assert.False(resInconnue.Succes);

        // Personne connecté
        _contexte.UtilisateurCourant = null;
        var resDeconnecte = await service.ChangerStatutAsync(1, StatutCommande.EnTraitement);
        Assert.False(resDeconnecte.Succes);

        // Exception du dépôt
        ConfigurerContexteNominal();
        _depot.ExceptionSimulee = new InvalidOperationException("Panne réseau");
        var resErreur = await service.ChangerStatutAsync(1, StatutCommande.EnTraitement);
        Assert.False(resErreur.Succes);
        Assert.Contains("Une erreur est survenue", resErreur.Message);
    }

    // ==================== ANNULATION ====================

    [Fact]
    public async Task AnnulerAsync_CaissierAnnuleNonPayee_ReussitAvecMotifNettoye()
    {
        ConfigurerContexteNominal();
        _contexte.UtilisateurCourant!.Role = RoleUtilisateur.Caissier;
        var cmd = AjouterCommandeDansDepot(StatutCommande.Recu, montantTotal: 1500m, montantPaye: 0m);
        var service = CreerService();

        var res = await service.AnnulerAsync(cmd.Id, "   Erreur de saisie du client   ");

        Assert.True(res.Succes);
        Assert.Equal(StatutCommande.Annule, cmd.Statut);
        var hist = Assert.Single(_depot.Historiques);
        Assert.Equal("Erreur de saisie du client", hist.Commentaire);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task AnnulerAsync_MotifVideOuBlanc_TransmetNull(string? motif)
    {
        ConfigurerContexteNominal();
        var cmd = AjouterCommandeDansDepot(StatutCommande.Recu, montantTotal: 1500m, montantPaye: 0m);
        var service = CreerService();

        var res = await service.AnnulerAsync(cmd.Id, motif);

        Assert.True(res.Succes);
        Assert.Null(_depot.Historiques.Single().Commentaire);
    }

    [Fact]
    public async Task AnnulerAsync_CommandePayee_RefuseCaissierAccepteAdmin()
    {
        ConfigurerContexteNominal();
        var cmd = AjouterCommandeDansDepot(StatutCommande.EnTraitement, montantTotal: 1500m, montantPaye: 500m);
        var service = CreerService();

        _contexte.UtilisateurCourant!.Role = RoleUtilisateur.Caissier;
        var resCaissier = await service.AnnulerAsync(cmd.Id, "Client mécontent");
        Assert.False(resCaissier.Succes);
        Assert.Equal("Seul un administrateur peut annuler une commande déjà payée", resCaissier.Message);
        Assert.Equal(StatutCommande.EnTraitement, cmd.Statut);

        _contexte.UtilisateurCourant!.Role = RoleUtilisateur.Admin;
        var resAdmin = await service.AnnulerAsync(cmd.Id, "Remboursement effectué");
        Assert.True(resAdmin.Succes);
        Assert.Equal(StatutCommande.Annule, cmd.Statut);
    }

    [Theory]
    [InlineData(StatutCommande.Retire)]
    [InlineData(StatutCommande.Annule)]
    public async Task AnnulerAsync_StatutTerminal_RefuseMemePourAdmin(StatutCommande statut)
    {
        ConfigurerContexteNominal();
        _contexte.UtilisateurCourant!.Role = RoleUtilisateur.Admin;
        var cmd = AjouterCommandeDansDepot(statut);
        var service = CreerService();

        var res = await service.AnnulerAsync(cmd.Id, "Test");

        Assert.False(res.Succes);
        Assert.Equal(statut, cmd.Statut);
    }

    [Fact]
    public async Task AnnulerAsync_Operateur_Refuse()
    {
        ConfigurerContexteNominal();
        _contexte.UtilisateurCourant!.Role = RoleUtilisateur.Operateur;
        var cmd = AjouterCommandeDansDepot(StatutCommande.Recu);
        var service = CreerService();

        var res = await service.AnnulerAsync(cmd.Id, "Test");

        Assert.False(res.Succes);
        Assert.Equal(StatutCommande.Recu, cmd.Statut);
    }

    // ==================== LECTURES & MAPPING DAPPER ====================

    [Fact]
    public async Task Lectures_NominalEtErreurDepot_FonctionnentProprement()
    {
        ConfigurerContexteNominal();
        var service = CreerService();
        var resCreation = await service.CreerAsync(new NouvelleCommande
        {
            ClientId = 1,
            Lignes = [new NouvelleLigne { TypeVetementId = 1, ServiceId = 1, Quantite = 2 }]
        });

        var recherche = await service.RechercherAsync(null);
        Assert.True(recherche.Succes);
        Assert.Single(recherche.Commandes);
        Assert.Equal(1, recherche.Total);

        var comptes = await service.CompterParStatutAsync();
        Assert.True(comptes.Succes);
        Assert.Equal(1, comptes.Valeur![StatutCommande.Recu]);

        var detail = await service.ObtenirDetailAsync(resCreation.CommandeId);
        Assert.True(detail.Succes);
        Assert.NotNull(detail.Valeur);
        Assert.Equal("Marie Ngono", detail.Valeur!.Commande.ClientNom);
        Assert.Single(detail.Valeur.Lignes);
        Assert.Single(detail.Valeur.Historique);

        var retards = await service.ObtenirEnRetardAsync();
        Assert.True(retards.Succes);
        Assert.Empty(retards.Valeur!);

        // En avançant l'horloge après le 27/11/2026 23:59:59, la commande devient en retard
        _horloge = new DateTime(2026, 11, 28, 8, 0, 0);
        var retardsApresEcheance = await service.ObtenirEnRetardAsync();
        Assert.True(retardsApresEcheance.Succes);
        Assert.Single(retardsApresEcheance.Valeur!);

        // Simulation d'une panne de base sur toutes les lectures
        _depot.ExceptionSimulee = new InvalidOperationException("Base indisponible");
        Assert.False((await service.RechercherAsync(null)).Succes);
        Assert.False((await service.CompterParStatutAsync()).Succes);
        Assert.False((await service.ObtenirDetailAsync(resCreation.CommandeId)).Succes);
        Assert.False((await service.ObtenirEnRetardAsync()).Succes);
    }

    [Fact]
    public void Dapper_MappingHistoriqueStatutDetailAvecAncienStatutNullOuTexte_Fonctionne()
    {
        DapperConfiguration.Initialiser();

        using var table = new DataTable();
        table.Columns.Add("id", typeof(int));
        table.Columns.Add("commande_id", typeof(int));
        table.Columns.Add("ancien_statut", typeof(string));
        table.Columns.Add("nouveau_statut", typeof(string));
        table.Columns.Add("date_changement", typeof(DateTime));
        table.Columns.Add("utilisateur_id", typeof(int));
        table.Columns.Add("utilisateur_nom", typeof(string));
        table.Columns.Add("commentaire", typeof(string));

        var horodatage = new DateTime(2026, 11, 24, 14, 30, 0);
        table.Rows.Add(1, 5, DBNull.Value, "Recu", horodatage, 1, "Administrateur", DBNull.Value);
        table.Rows.Add(2, 5, "Recu", "EnTraitement", horodatage.AddMinutes(10), 2, "Caissier Test", "Prise en charge");

        using var reader = table.CreateDataReader();
        var parseur = reader.GetRowParser<HistoriqueStatutDetail>();
        var resultats = new List<HistoriqueStatutDetail>();
        while (reader.Read())
            resultats.Add(parseur(reader));

        Assert.Equal(2, resultats.Count);
        Assert.Null(resultats[0].AncienStatut);
        Assert.Equal(StatutCommande.Recu, resultats[0].NouveauStatut);
        Assert.Null(resultats[0].Commentaire);

        Assert.Equal(StatutCommande.Recu, resultats[1].AncienStatut);
        Assert.Equal(StatutCommande.EnTraitement, resultats[1].NouveauStatut);
        Assert.Equal("Prise en charge", resultats[1].Commentaire);
        Assert.Equal("Caissier Test", resultats[1].UtilisateurNom);
    }
}
