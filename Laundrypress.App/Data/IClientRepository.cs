using System.Data.Common;
using Laundrypress.App.Models;

namespace Laundrypress.App.Data;

/// <summary>
/// Contrat d'accès aux clients et à leurs points de fidélité en base de données.
/// Les méthodes de modification de points acceptent une DbTransaction optionnelle
/// afin que les futurs modules (Dépôt, Retrait) puissent les inclure dans leur transaction.
/// Interface injectable permettant les tests unitaires sans PostgreSQL.
/// </summary>
public interface IClientRepository
{
    List<Client> Rechercher(string? texte, int limite = 200);
    int CompterClients(string? texte);
    Client? ObtenirParId(int id);
    Client? ObtenirParTelephone(string telephoneNormalise);
    int Ajouter(Client client);
    void Modifier(Client client);
    void DefinirConsentementWhatsApp(int clientId, bool accepte) => throw new NotSupportedException();
    void Supprimer(int id);

    int CompterCommandes(int clientId);
    List<Commande> ObtenirHistorique(int clientId, int limite = 100);

    int AjouterPoints(int clientId, int points, DbTransaction? transaction = null);
    int? RetirerPoints(int clientId, int points, DbTransaction? transaction = null);
}
