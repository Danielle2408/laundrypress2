using System.Data.Common;
using Laundrypress.App.Models;

namespace Laundrypress.App.Data;

/// <summary>
/// Contrat d'accès aux commandes, leurs articles et leur historique de statuts.
/// Les méthodes d'écriture acceptent une transaction optionnelle afin de garantir
/// l'atomicité lorsqu'elles participent à une opération plus large (dépôt, retrait).
/// </summary>
public interface ICommandeRepository
{
    int Creer(Commande commande, IReadOnlyList<LigneCommande> lignes, int utilisateurId, DbTransaction? transaction = null);
    Commande? ObtenirParId(int id);
    Commande? ObtenirParTicket(string numeroTicket);
    List<CommandeListeItem> Rechercher(string? texte, StatutCommande? statut, bool enRetardSeulement, int limite = 200);
    int CompterRecherche(string? texte, StatutCommande? statut, bool enRetardSeulement);
    Dictionary<StatutCommande, int> CompterParStatut();
    List<LigneCommandeDetail> ObtenirLignes(int commandeId);
    List<HistoriqueStatutDetail> ObtenirHistorique(int commandeId);

    bool ChangerStatut(
        int commandeId,
        StatutCommande ancienStatut,
        StatutCommande nouveauStatut,
        int utilisateurId,
        string? commentaire,
        DateTime? dateRetrait,
        DbTransaction? transaction = null);

    int ObtenirDernierNumeroTicket(DateTime jour);
    List<CommandeListeItem> ObtenirEnRetard();
    List<CommandeListeItem> ObtenirEnCoursLesPlusAnciennes(int limite=5);
}
