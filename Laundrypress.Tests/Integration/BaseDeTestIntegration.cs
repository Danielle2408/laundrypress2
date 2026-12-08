using Npgsql;
using Xunit.Sdk;

namespace Laundrypress.Tests.Integration;

public sealed class FaitSiBaseDeTestAttribute : FactAttribute
{
    public FaitSiBaseDeTestAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("LAUNDRYPRESS_TEST_DB")))
            Skip = "Définir LAUNDRYPRESS_TEST_DB pour exécuter les tests PostgreSQL d'intégration.";
    }
}

public sealed class BaseDeTestFixture
{
    public string Chaine { get; }
    public NpgsqlConnectionStringBuilder Parametres { get; }

    public BaseDeTestFixture()
    {
        Chaine = Environment.GetEnvironmentVariable("LAUNDRYPRESS_TEST_DB")
            ?? throw new InvalidOperationException("LAUNDRYPRESS_TEST_DB est obligatoire pour cette fixture.");
        Parametres = new NpgsqlConnectionStringBuilder(Chaine);
        if (!(Parametres.Database ?? string.Empty).EndsWith("_test", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("La base d'intégration doit avoir un nom se terminant par _test.");
    }
}
