using System.Data.Common;
using Laundrypress.App.Models;

namespace Laundrypress.App.Data;

/// <summary>Accès aux incidents et aux commandes abandonnées.</summary>
public interface IIncidentRepository
{
    int Declarer(Incident incident, DbTransaction? transaction = null);
    List<IncidentDetail> ObtenirTous(bool seulementOuverts, string? texte, int limite = 300);
    IncidentDetail? ObtenirParId(int id);
    List<IncidentDetail> ObtenirParCommande(int commandeId);
    bool Resoudre(int id, string resolution, int utilisateurId);
    int CompterOuverts();
    int CompterResolus();
    List<CommandeAbandonnee> ObtenirCommandesAbandonnees(int jours);
    int CompterAbandonnees(int jours);
}
