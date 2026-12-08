using System.IO;
using System.Reflection;
using Dapper;
using Laundrypress.App.Helpers;

namespace Laundrypress.App.Data;

/// <summary>
/// Initialise le schéma et les données de la base au démarrage.
/// Idempotent et protégé par un verrou consultatif PostgreSQL pour
/// éviter les conflits si deux instances démarrent en même temps.
/// </summary>
public class DatabaseInitializer
{
    // Constante arbitraire pour le verrou consultatif PostgreSQL.
    // Doit être unique à l'application pour ne pas interférer avec d'autres.
    private const long VerrouConsultatifId = 7_301_983_001;

    private readonly DbConnectionFactory _fabrique;

    public DatabaseInitializer(DbConnectionFactory fabrique)
    {
        _fabrique = fabrique;
    }

    /// <summary>
    /// Applique le schéma SQL et, si la base est vierge, les données de départ
    /// et l'administrateur par défaut. Rejouable sans effet.
    /// </summary>
    public async Task InitialiserAsync()
    {
        try
        {
            await using var connexion = await _fabrique.CreerOuverteAsync();
            await using var transaction = await connexion.BeginTransactionAsync();

            // Verrou consultatif transactionnel : empêche deux démarrages
            // simultanés de créer les tables en double
            await connexion.ExecuteAsync(
                "SELECT pg_advisory_xact_lock(@id)",
                new { id = VerrouConsultatifId },
                transaction);

            // Détermine si la base est vierge AVANT d'exécuter le schéma
            var baseVierge = await connexion.ExecuteScalarAsync<bool>(
                "SELECT to_regclass('public.schema_version') IS NULL",
                transaction: transaction);

            // Applique le schéma (idempotent grâce à IF NOT EXISTS)
            var scriptSchema = LireRessourceEmbarquee("schema.sql");
            await connexion.ExecuteAsync(scriptSchema, transaction: transaction);

            Journal.Info("Schéma de la base appliqué avec succès");

            // Données de départ uniquement si la base était vierge
            if (baseVierge)
            {
                var scriptSeed = LireRessourceEmbarquee("seed.sql");
                await connexion.ExecuteAsync(scriptSeed, transaction: transaction);
                Journal.Info("Données de départ insérées (base vierge)");
            }

            // Administrateur par défaut si la table utilisateur est vide
            var nombreUtilisateurs = await connexion.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM utilisateur",
                transaction: transaction);

            if (nombreUtilisateurs == 0)
            {
                // Mot de passe initial imposé par le cahier; changement obligatoire à la première connexion.
                var hashAdmin = MotDePasseHelper.Hacher("admin123");
                await connexion.ExecuteAsync(
                    @"INSERT INTO utilisateur (nom, login, mot_de_passe_hash, role, actif, doit_changer_mot_de_passe)
                      VALUES ('Administrateur', 'admin', @hash, 'Admin', true, true)",
                    new { hash = hashAdmin },
                    transaction);

                Journal.Info("Administrateur par défaut créé (login : admin, mot de passe temporaire)");
            }

            // Les imports peuvent renseigner les identifiants explicitement ; réaligner chaque séquence évite les collisions ensuite.
            await connexion.ExecuteAsync(@"DO $bloc$
DECLARE r record; seq text; maxi bigint;
BEGIN
  FOR r IN SELECT table_name FROM information_schema.columns
           WHERE table_schema='public' AND column_name='id'
             AND (is_identity='YES' OR column_default LIKE 'nextval(%')
  LOOP
    seq := pg_get_serial_sequence(format('%I.%I','public',r.table_name), 'id');
    IF seq IS NOT NULL THEN
      EXECUTE format('SELECT MAX(id) FROM %I.%I', 'public', r.table_name) INTO maxi;
      PERFORM setval(seq, COALESCE(maxi, 1), maxi IS NOT NULL);
    END IF;
  END LOOP;
END $bloc$;", transaction: transaction);

            await transaction.CommitAsync();
        }
        catch (Exception ex)
        {
            Journal.Erreur("Échec de l'initialisation de la base de données", ex);
            throw new InvalidOperationException(
                "Impossible d'initialiser la base de données. " +
                "Vérifiez la connexion et consultez le journal pour plus de détails.",
                ex);
        }
    }

    /// <summary>
    /// Lit un script SQL embarqué en tant que ressource de l'assembly.
    /// </summary>
    public static string LireRessourceEmbarquee(string nom)
    {
        var assembly = Assembly.GetExecutingAssembly();
        using var flux = assembly.GetManifestResourceStream(nom)
            ?? throw new InvalidOperationException(
                $"Ressource embarquée '{nom}' introuvable dans l'assembly.");

        using var lecteur = new StreamReader(flux, System.Text.Encoding.UTF8);
        return lecteur.ReadToEnd();
    }
}
