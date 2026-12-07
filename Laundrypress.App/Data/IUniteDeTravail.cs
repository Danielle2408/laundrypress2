using System.Data.Common;

namespace Laundrypress.App.Data;

/// <summary>Transaction partagée par plusieurs dépôts pour qu'une opération métier soit tout-ou-rien.</summary>
public interface IUniteDeTravail : IAsyncDisposable
{
    DbTransaction? Transaction { get; }
    Task CommitAsync();
    Task RollbackAsync();
}

public interface IFabriqueUniteDeTravail
{
    Task<IUniteDeTravail> DemarrerAsync();
}
