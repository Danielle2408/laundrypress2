using System.Data.Common;
using Laundrypress.App.Data;
using Laundrypress.App.Models;
using Laundrypress.App.Services;

namespace Laundrypress.Tests;

/// <summary>
/// Tests de ClientService avec un faux dépôt en mémoire.
/// Aucune dépendance à PostgreSQL, WPF ni appsettings.json.
/// </summary>
public class ClientServiceTests
{
    private sealed class FauxClientRepository : IClientRepository
    {
        public List<Client> Clients { get; } = [];
        public Dictionary<int, List<Commande>> CommandesParClient { get; } = [];
        public Exception? ExceptionSimulee { get; set; }

        private int _prochainId = 1;

        public List<Client> Rechercher(string? texte, int limite = 200)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;

            IEnumerable<Client> req = Clients;
            if (!string.IsNullOrWhiteSpace(texte))
            {
                var propre = texte.Trim();
                req = req.Where(c =>
                    c.Nom.Contains(propre, StringComparison.OrdinalIgnoreCase) ||
                    c.Telephone.Contains(propre, StringComparison.OrdinalIgnoreCase));
            }

            return req.OrderBy(c => c.Nom, StringComparer.OrdinalIgnoreCase)
                .Take(Math.Max(1, limite))
                .ToList();
        }

        public int CompterClients(string? texte)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;
            return Rechercher(texte, int.MaxValue).Count;
        }

        public Client? ObtenirParId(int id)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;
            return Clients.FirstOrDefault(c => c.Id == id);
        }

        public Client? ObtenirParTelephone(string telephoneNormalise)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;
            return Clients.FirstOrDefault(c => c.Telephone == telephoneNormalise);
        }

        public int Ajouter(Client client)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;

            var copie = new Client
            {
                Id = _prochainId++,
                Nom = client.Nom,
                Telephone = client.Telephone,
                Email = client.Email,
                Adresse = client.Adresse,
                PointsFidelite = client.PointsFidelite,
                CreeLe = client.CreeLe == default ? DateTime.Now : client.CreeLe
            };
            Clients.Add(copie);
            return copie.Id;
        }

        public void Modifier(Client client)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;

            var existant = Clients.First(c => c.Id == client.Id);
            existant.Nom = client.Nom;
            existant.Telephone = client.Telephone;
            existant.Email = client.Email;
            existant.Adresse = client.Adresse;
        }

        public void Supprimer(int id)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;
            Clients.RemoveAll(c => c.Id == id);
        }

        public int CompterCommandes(int clientId)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;
            return CommandesParClient.TryGetValue(clientId, out var liste) ? liste.Count : 0;
        }

        public List<Commande> ObtenirHistorique(int clientId, int limite = 100)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;
            if (!CommandesParClient.TryGetValue(clientId, out var liste))
                return [];

            return liste.OrderByDescending(c => c.DateDepot).Take(limite).ToList();
        }

        public int AjouterPoints(int clientId, int points, DbTransaction? transaction = null)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;
            var client = Clients.First(c => c.Id == clientId);
            client.PointsFidelite += points;
            return client.PointsFidelite;
        }

        public int? RetirerPoints(int clientId, int points, DbTransaction? transaction = null)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;
            var client = Clients.FirstOrDefault(c => c.Id == clientId);
            if (client is null || client.PointsFidelite < points)
                return null;

            client.PointsFidelite -= points;
            return client.PointsFidelite;
        }
    }

    private readonly FauxClientRepository _depot = new();

    private ClientService CreerService(bool autorise = true) =>
        new(_depot, () => autorise);

    // ==================== AUTORISATION ====================

    [Fact]
    public void Operations_SansAutorisation_RefusentProprement()
    {
        _depot.Ajouter(new Client { Nom = "Awa Mbarga", Telephone = "+237677123456" });
        var service = CreerService(autorise: false);

        var recherche = service.Rechercher("");
        Assert.False(recherche.Succes);
        Assert.Empty(recherche.Clients);

        var ajout = service.Ajouter(new Client { Nom = "Test", Telephone = "699112233" });
        Assert.False(ajout.Succes);
        Assert.Equal("Accès refusé", ajout.Message);

        var modif = service.Modifier(new Client { Id = 1, Nom = "Awa", Telephone = "677123456" });
        Assert.False(modif.Succes);
        Assert.Equal("Accès refusé", modif.Message);

        var suppression = service.Supprimer(1);
        Assert.False(suppression.Succes);
        Assert.Equal("Accès refusé", suppression.Message);
        Assert.Single(_depot.Clients);
    }

    // ==================== VALIDATION DES CHAMPS ====================

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Ajouter_NomVide_EchoueAvecErreurSurChampNom(string nomInvalide)
    {
        var service = CreerService();

        var resultat = service.Ajouter(new Client
        {
            Nom = nomInvalide,
            Telephone = "677 12 34 56"
        });

        Assert.False(resultat.Succes);
        Assert.True(resultat.Erreurs.ContainsKey(nameof(Client.Nom)));
        Assert.Empty(_depot.Clients);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("123")]
    [InlineData("")]
    public void Ajouter_TelephoneInvalide_EchoueAvecErreurSurChampTelephone(string telInvalide)
    {
        var service = CreerService();

        var resultat = service.Ajouter(new Client
        {
            Nom = "Jean Fotso",
            Telephone = telInvalide
        });

        Assert.False(resultat.Succes);
        Assert.Equal("Numéro de téléphone invalide", resultat.Erreurs[nameof(Client.Telephone)]);
        Assert.Empty(_depot.Clients);
    }

    [Theory]
    [InlineData("pas-un-email")]
    [InlineData("jean@")]
    [InlineData("jean@domaine")]
    [InlineData("jean test@domaine.cm")]
    public void Ajouter_EmailInvalide_EchoueAvecErreurSurChampEmail(string emailInvalide)
    {
        var service = CreerService();

        var resultat = service.Ajouter(new Client
        {
            Nom = "Jean Fotso",
            Telephone = "677123456",
            Email = emailInvalide
        });

        Assert.False(resultat.Succes);
        Assert.True(resultat.Erreurs.ContainsKey(nameof(Client.Email)));
        Assert.Empty(_depot.Clients);
    }

    [Fact]
    public void Ajouter_ClientValide_EnregistreTelephoneNormalise()
    {
        var service = CreerService();

        var resultat = service.Ajouter(new Client
        {
            Nom = "  Awa Mbarga  ",
            Telephone = "(+237) 677-12-34-56",
            Email = "  awa@exemple.cm  ",
            Adresse = "  Bastos, Yaoundé  "
        });

        Assert.True(resultat.Succes);
        Assert.NotNull(resultat.Client);
        Assert.Equal("Awa Mbarga", resultat.Client.Nom);
        Assert.Equal("+237677123456", resultat.Client.Telephone);
        Assert.Equal("awa@exemple.cm", resultat.Client.Email);
        Assert.Equal("Bastos, Yaoundé", resultat.Client.Adresse);
        Assert.Single(_depot.Clients);
        Assert.Equal("+237677123456", _depot.Clients[0].Telephone);
    }

    // ==================== DÉTECTION DES DOUBLONS ====================

    [Fact]
    public void Ajouter_DoublonFormatsDifferents_RetourneMessageExactAvecNomProprietaire()
    {
        var service = CreerService();
        service.Ajouter(new Client
        {
            Nom = "Awa Mbarga",
            Telephone = "677 12 34 56"
        });

        // Même numéro saisi sous un autre format
        var doublon = service.Ajouter(new Client
        {
            Nom = "Paul Biya",
            Telephone = "00237 677-12-34-56"
        });

        Assert.False(doublon.Succes);
        Assert.Equal("Ce numéro appartient déjà à Awa Mbarga", doublon.Message);
        Assert.Equal("Ce numéro appartient déjà à Awa Mbarga", doublon.Erreurs[nameof(Client.Telephone)]);
        Assert.Single(_depot.Clients);
    }

    [Fact]
    public void Modifier_GarderSonPropreNumeroPermis_NumeroDunAutreRefuse()
    {
        var service = CreerService();
        var client1 = service.Ajouter(new Client { Nom = "Awa Mbarga", Telephone = "677123456" }).Client!;
        var client2 = service.Ajouter(new Client { Nom = "Paul Ngono", Telephone = "699112233" }).Client!;

        // Client 2 garde son propre numéro (écrit sous format "00237...") : permis
        var modifPerso = service.Modifier(new Client
        {
            Id = client2.Id,
            Nom = "Paul Ngono-Meka",
            Telephone = "00237699112233",
            Email = "paul@exemple.cm"
        });

        Assert.True(modifPerso.Succes);
        Assert.Equal("Paul Ngono-Meka", _depot.ObtenirParId(client2.Id)!.Nom);

        // Client 2 tente de prendre le numéro de Client 1 sous un format différent : refusé
        var modifDoublon = service.Modifier(new Client
        {
            Id = client2.Id,
            Nom = "Paul Ngono-Meka",
            Telephone = "+237 677 12 34 56"
        });

        Assert.False(modifDoublon.Succes);
        Assert.Equal("Ce numéro appartient déjà à Awa Mbarga", modifDoublon.Message);
        Assert.Equal("+237699112233", _depot.ObtenirParId(client2.Id)!.Telephone);
    }

    // ==================== SUPPRESSION ====================

    [Fact]
    public void Supprimer_AvecCommandes_RefuseAvecNombreCommandes()
    {
        var service = CreerService();
        var client = service.Ajouter(new Client { Nom = "Awa Mbarga", Telephone = "677123456" }).Client!;
        _depot.CommandesParClient[client.Id] =
        [
            new Commande { NumeroTicket = "PR-20261128-0001", MontantTotal = 2500 },
            new Commande { NumeroTicket = "PR-20261128-0002", MontantTotal = 4000 }
        ];

        var resultat = service.Supprimer(client.Id);

        Assert.False(resultat.Succes);
        Assert.Equal("Ce client a 2 commande(s) : suppression impossible", resultat.Message);
        Assert.Single(_depot.Clients);
    }

    [Fact]
    public void Supprimer_SansCommandes_SupprimeClient()
    {
        var service = CreerService();
        var client = service.Ajouter(new Client { Nom = "Awa Mbarga", Telephone = "677123456" }).Client!;

        var resultat = service.Supprimer(client.Id);

        Assert.True(resultat.Succes);
        Assert.Empty(_depot.Clients);
    }

    [Theory]
    [InlineData("677 12 34 56")]
    [InlineData("00237 677-12-34-56")]
    public async Task ObtenirParTelephoneAsync_NormaliseEtRetourneLeClient(string telephone)
    {
        var service = CreerService();
        var client = service.Ajouter(new Client { Nom = "Awa Mbarga", Telephone = "+237677123456" }).Client!;

        var resultat = await service.ObtenirParTelephoneAsync(telephone);

        Assert.NotNull(resultat);
        Assert.Equal(client.Id, resultat.Id);
    }

    [Fact]
    public async Task ObtenirParTelephoneAsync_NumeroInconnuOuInvalide_RetourneNull()
    {
        var service = CreerService();
        Assert.Null(await service.ObtenirParTelephoneAsync("699 00 11 22"));
        Assert.Null(await service.ObtenirParTelephoneAsync("abc"));
        Assert.Null(await service.ObtenirParTelephoneAsync(""));
    }

    // ==================== ERREUR BASE INJOIGNABLE ====================

    [Fact]
    public void ExceptionDepot_NeLevePasDExceptionEtRetourneEchecPropre()
    {
        _depot.ExceptionSimulee = new InvalidOperationException("PostgreSQL arrêté");
        var service = CreerService();

        var r1 = service.Rechercher("");
        var r2 = service.Ajouter(new Client { Nom = "Awa", Telephone = "677123456" });
        var r3 = service.Modifier(new Client { Id = 1, Nom = "Awa", Telephone = "677123456" });
        var r4 = service.Supprimer(1);
        var r5 = service.ObtenirHistorique(1);

        Assert.False(r1.Succes);
        Assert.Contains("Base de données injoignable", r1.Message);
        Assert.False(r2.Succes);
        Assert.Contains("Base de données injoignable", r2.Message);
        Assert.False(r3.Succes);
        Assert.Contains("Base de données injoignable", r3.Message);
        Assert.False(r4.Succes);
        Assert.Contains("Base de données injoignable", r4.Message);
        Assert.False(r5.Succes);
        Assert.Contains("Base de données injoignable", r5.Message);
    }
}
