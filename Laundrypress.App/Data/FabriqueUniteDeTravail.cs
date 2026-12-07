namespace Laundrypress.App.Data;

/// <summary>Ouvre une connexion isolée dont la durée de vie est liée à une opération métier.</summary>
public sealed class FabriqueUniteDeTravail : IFabriqueUniteDeTravail
{
    private readonly DbConnectionFactory _connexions;

    public FabriqueUniteDeTravail(DbConnectionFactory connexions) =>
        _connexions = connexions ?? throw new ArgumentNullException(nameof(connexions));

    public async Task<IUniteDeTravail> DemarrerAsync()
    {
        var connexion = await _connexions.CreerOuverteAsync().ConfigureAwait(false);
        try
        {
            var transaction = await connexion.BeginTransactionAsync().ConfigureAwait(false);
            return new UniteDeTravail(connexion, transaction);
        }
        catch
        {
            await connexion.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }
}
