using System.Data.Common;
using Laundrypress.App.Helpers;

namespace Laundrypress.App.Data;

/// <summary>Possède la connexion et sa transaction jusqu'à validation ou annulation.</summary>
public sealed class UniteDeTravail : IUniteDeTravail
{
    private readonly DbConnection _connexion;
    private readonly DbTransaction _transaction;
    private bool _terminee;
    private bool _disposee;

    public UniteDeTravail(DbConnection connexion, DbTransaction transaction)
    {
        _connexion = connexion ?? throw new ArgumentNullException(nameof(connexion));
        _transaction = transaction ?? throw new ArgumentNullException(nameof(transaction));
    }

    public DbTransaction? Transaction => _transaction;

    public async Task CommitAsync()
    {
        VerifierOuverte();
        await _transaction.CommitAsync().ConfigureAwait(false);
        _terminee = true;
    }

    public async Task RollbackAsync()
    {
        VerifierOuverte();
        if (_terminee) return;
        await _transaction.RollbackAsync().ConfigureAwait(false);
        _terminee = true;
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposee) return;
        _disposee = true;
        if (!_terminee)
        {
            try
            {
                // Une sortie anticipée ne doit jamais laisser une transaction ouverte ou validée implicitement.
                await _transaction.RollbackAsync().ConfigureAwait(false);
                _terminee = true;
            }
            catch (Exception ex) { Journal.Erreur("Impossible d'annuler automatiquement l'unité de travail", ex); }
        }

        try { await _transaction.DisposeAsync().ConfigureAwait(false); }
        catch (Exception ex) { Journal.Erreur("Impossible de libérer la transaction", ex); }
        try { await _connexion.DisposeAsync().ConfigureAwait(false); }
        catch (Exception ex) { Journal.Erreur("Impossible de fermer la connexion de l'unité de travail", ex); }
    }

    private void VerifierOuverte()
    {
        ObjectDisposedException.ThrowIf(_disposee, this);
        if (_terminee) throw new InvalidOperationException("L'unité de travail est déjà terminée.");
    }
}
