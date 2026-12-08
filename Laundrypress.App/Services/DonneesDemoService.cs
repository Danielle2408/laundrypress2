using Dapper;
using Laundrypress.App.Data;
using Laundrypress.App.Helpers;

namespace Laundrypress.App.Services;

public sealed record ResultatDonneesDemo(bool Succes,string Message,int Clients,int Commandes);

/// <summary>Charge ou retire les données d'exemple pour une présentation.</summary>
public sealed class DonneesDemoService
{
    private readonly DbConnectionFactory _fabrique;
    private readonly Func<bool> _estAutorise;

    public DonneesDemoService(DbConnectionFactory fabrique, Func<bool>? estAutorise = null)
    {
        _fabrique = fabrique ?? throw new ArgumentNullException(nameof(fabrique));
        _estAutorise = estAutorise ?? (() => Session.EstAdmin);
    }

    public async Task<ResultatDonneesDemo> ChargerAsync()
    {
        if (!_estAutorise()) return new(false, "Cette action est réservée à un administrateur.", 0, 0);
        try
        {
            await using var c=await _fabrique.CreerOuverteAsync();await using var tx=await c.BeginTransactionAsync();
            var avantClients=await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM client WHERE email LIKE '%@demo.laundrypress'",transaction:tx);
            var avantCommandes=await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM commande WHERE remarque LIKE '%[DEMO]%'",transaction:tx);
            await c.ExecuteAsync(DatabaseInitializer.LireRessourceEmbarquee("seed_demo.sql"),transaction:tx);await tx.CommitAsync();
            var apresClients=await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM client WHERE email LIKE '%@demo.laundrypress'");
            var apresCommandes=await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM commande WHERE remarque LIKE '%[DEMO]%'");
            return new(true,apresCommandes==avantCommandes?"Les données de démonstration sont déjà présentes.":"Données de démonstration chargées.",apresClients-avantClients,apresCommandes-avantCommandes);
        }
        catch(Exception ex){Journal.Erreur("Chargement des données de démonstration impossible",ex);return new(false,"Une erreur est survenue pendant le chargement des données de démonstration. Consultez le journal.",0,0);}
    }
    public async Task<ResultatDonneesDemo> SupprimerAsync()
    {
        if (!_estAutorise()) return new(false, "Cette action est réservée à un administrateur.", 0, 0);
        try
        {
            await using var c=await _fabrique.CreerOuverteAsync();await using var tx=await c.BeginTransactionAsync();
            var commandes=await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM commande WHERE remarque LIKE '%[DEMO]%'",transaction:tx);
            var clients=await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM client WHERE email LIKE '%@demo.laundrypress'",transaction:tx);
            await c.ExecuteAsync(@"
DELETE FROM incident WHERE commande_id IN (SELECT id FROM commande WHERE remarque LIKE '%[DEMO]%');
DELETE FROM paiement WHERE commande_id IN (SELECT id FROM commande WHERE remarque LIKE '%[DEMO]%');
DELETE FROM historique_statut WHERE commande_id IN (SELECT id FROM commande WHERE remarque LIKE '%[DEMO]%');
DELETE FROM ligne_commande WHERE commande_id IN (SELECT id FROM commande WHERE remarque LIKE '%[DEMO]%');
DELETE FROM commande WHERE remarque LIKE '%[DEMO]%';
DELETE FROM client cl WHERE cl.email LIKE '%@demo.laundrypress' AND NOT EXISTS (SELECT 1 FROM commande c WHERE c.client_id=cl.id);",transaction:tx);
            await tx.CommitAsync();return new(true,"Données de démonstration supprimées.",clients,commandes);
        }
        catch(Exception ex){Journal.Erreur("Suppression des données de démonstration impossible",ex);return new(false,"Impossible de supprimer les données de démonstration.",0,0);}
    }
}
