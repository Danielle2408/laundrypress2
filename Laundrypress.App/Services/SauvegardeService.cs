using System.Diagnostics;
using System.IO;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;

namespace Laundrypress.App.Services;

/// <summary>
/// Service de sauvegarde de la base PostgreSQL via pg_dump.
/// Le mot de passe est transmis par la variable d'environnement PGPASSWORD
/// du processus enfant uniquement : il n'apparaît jamais dans les arguments
/// de la ligne de commande, dans les journaux ni nulle part d'autre.
/// </summary>
public class SauvegardeService
{
    private readonly ConfigService _configService;

    public SauvegardeService(ConfigService configService)
    {
        _configService = configService ?? throw new ArgumentNullException(nameof(configService));
    }

    /// <summary>
    /// Cherche pg_dump.exe dans les installations PostgreSQL standard
    /// (C:\Program Files\PostgreSQL\*\bin, version la plus récente d'abord),
    /// puis dans le PATH système. Renvoie null si introuvable.
    /// Les paramètres optionnels permettent de tester sans accès disque.
    /// </summary>
    public static string? TrouverPgDump(
        Func<string, bool>? fichierExiste = null,
        IEnumerable<string>? dossiersCandidats = null)
    {
        fichierExiste ??= File.Exists;

        if (dossiersCandidats is null)
        {
            // Cherche dans les installations PostgreSQL classiques sur Windows,
            // en commençant par la version la plus récente
            const string racine = @"C:\Program Files\PostgreSQL";
            var dossiers = new List<string>();

            if (Directory.Exists(racine))
            {
                foreach (var dossier in Directory.GetDirectories(racine))
                    dossiers.Add(Path.Combine(dossier, "bin"));
            }

            // Ajoute les dossiers du PATH pour couvrir les installations personnalisées
            var path = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
            foreach (var segment in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
                dossiers.Add(segment.Trim());

            dossiersCandidats = dossiers;
        }

        // Trie les dossiers versionnés (ex. PostgreSQL\16\bin avant 14\bin) par version décroissante,
        // tout en conservant l'ordre initial des dossiers du PATH après les versions connues.
        var candidatsTries = dossiersCandidats
            .Select((dossier, index) => (dossier, version: ExtraireVersionPostgreSql(dossier), index))
            .OrderByDescending(x => x.version is not null)
            .ThenByDescending(x => x.version)
            .ThenBy(x => x.index)
            .Select(x => x.dossier);

        foreach (var dossier in candidatsTries)
        {
            if (string.IsNullOrWhiteSpace(dossier))
                continue;

            var chemin = Path.Combine(dossier, "pg_dump.exe");
            if (fichierExiste(chemin))
                return chemin;
        }

        return null;
    }

    private static Version? ExtraireVersionPostgreSql(string dossier)
    {
        if (string.IsNullOrWhiteSpace(dossier))
            return null;

        var propre = dossier.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var segment = Path.GetFileName(propre);

        // Si le dossier se termine par \bin, on examine le dossier parent (le numéro de version)
        if (string.Equals(segment, "bin", StringComparison.OrdinalIgnoreCase))
        {
            var parent = Path.GetDirectoryName(propre);
            if (string.IsNullOrEmpty(parent))
                return null;
            segment = Path.GetFileName(parent);
        }

        if (int.TryParse(segment, out var majeur))
            return new Version(majeur, 0);

        return Version.TryParse(segment, out var versionComplete) ? versionComplete : null;
    }

    /// <summary>
    /// Construit les arguments de pg_dump pour un export au format personnalisé.
    /// Le mot de passe n'apparaît JAMAIS dans les arguments.
    /// </summary>
    public static string ConstruireArguments(ParametresConnexion p, string cheminFichier)
    {
        ArgumentNullException.ThrowIfNull(p);
        if (string.IsNullOrWhiteSpace(cheminFichier))
            throw new ArgumentException("Le chemin du fichier de sauvegarde est obligatoire.", nameof(cheminFichier));

        // -F c : format personnalisé compressé, restaurable avec pg_restore
        return $"-h {p.Hote} -p {p.Port} -U {p.Utilisateur} -d {p.Base} -F c -f \"{cheminFichier}\"";
    }

    /// <summary>
    /// Lance pg_dump de manière asynchrone, hors du thread d'interface.
    /// Le mot de passe est transmis via PGPASSWORD dans l'environnement
    /// du processus enfant uniquement. Attend 2 minutes maximum.
    /// </summary>
    public async Task<ResultatOperation> SauvegarderAsync(string cheminFichier)
    {
        if (string.IsNullOrWhiteSpace(cheminFichier))
            return new ResultatOperation(false, "Aucun fichier de destination sélectionné.");

        var cheminPgDump = TrouverPgDump();
        if (cheminPgDump is null)
        {
            return new ResultatOperation(false,
                "pg_dump est introuvable : installez les outils en ligne de commande de PostgreSQL ou sauvegardez depuis le PC hôte");
        }

        var parametres = _configService.Obtenir();
        var arguments = ConstruireArguments(parametres, cheminFichier);

        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = cheminPgDump,
                Arguments = arguments,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true
            };

            // Le mot de passe est transmis via la variable d'environnement
            // du processus enfant pour qu'il n'apparaisse jamais en ligne de commande
            startInfo.Environment["PGPASSWORD"] = parametres.MotDePasse;

            var resultat = await Task.Run(async () =>
            {
                using var processus = Process.Start(startInfo);
                if (processus is null)
                    return new ResultatOperation(false, "Impossible de lancer pg_dump.");

                using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(2));

                // Lecture asynchrone de stderr en parallèle de l'attente de fin,
                // afin d'appliquer réellement le délai maximal de 2 minutes.
                var erreurTache = processus.StandardError.ReadToEndAsync(cts.Token);

                try
                {
                    await processus.WaitForExitAsync(cts.Token);
                }
                catch (OperationCanceledException)
                {
                    try { processus.Kill(entireProcessTree: true); } catch { /* Meilleur effort pour arrêter le processus */ }
                    return new ResultatOperation(false, "La sauvegarde a dépassé le délai de 2 minutes.");
                }

                var erreurSortie = await erreurTache;

                if (processus.ExitCode != 0)
                {
                    // Journalise l'erreur technique sans exposer le mot de passe
                    Journal.Erreur($"pg_dump a échoué (code {processus.ExitCode}) : {erreurSortie}");
                    return new ResultatOperation(false, $"pg_dump a échoué (code {processus.ExitCode}). Vérifiez la connexion au serveur.");
                }

                return new ResultatOperation(true, "Sauvegarde terminée");
            });

            if (!resultat.Succes)
            {
                SupprimerFichierPartiel(cheminFichier);
                return resultat;
            }

            // Vérification finale : le fichier existe et n'est pas vide
            if (!File.Exists(cheminFichier) || new FileInfo(cheminFichier).Length == 0)
            {
                SupprimerFichierPartiel(cheminFichier);
                return new ResultatOperation(false, "Le fichier de sauvegarde est vide ou absent. La sauvegarde a échoué.");
            }

            return new ResultatOperation(true, $"Sauvegarde créée : {Path.GetFileName(cheminFichier)}");
        }
        catch (Exception ex)
        {
            Journal.Erreur("Erreur inattendue lors de la sauvegarde", ex);
            SupprimerFichierPartiel(cheminFichier);
            return new ResultatOperation(false, "Erreur inattendue lors de la sauvegarde. Consultez le journal.");
        }
    }

    /// <summary>
    /// Supprime un fichier partiel en cas d'échec, pour ne pas laisser
    /// un fichier corrompu que l'utilisateur pourrait confondre avec une sauvegarde valide.
    /// </summary>
    private static void SupprimerFichierPartiel(string chemin)
    {
        try
        {
            if (File.Exists(chemin))
                File.Delete(chemin);
        }
        catch (Exception ex)
        {
            Journal.Erreur($"Impossible de supprimer le fichier partiel '{chemin}'", ex);
        }
    }
}
