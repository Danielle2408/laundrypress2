using System.IO;
using System.Text.RegularExpressions;

namespace Laundrypress.App.Helpers;

/// <summary>
/// Journal applicatif minimaliste. Écrit dans un fichier texte quotidien.
/// Thread-safe, ne lève JAMAIS d'exception (un journal en panne ne doit
/// pas faire planter l'application).
/// Ne journalise jamais un mot de passe ni une chaîne de connexion complète.
/// </summary>
public static class Journal
{
    private static readonly object _verrou = new();

    /// <summary>
    /// Enregistre un message d'information.
    /// </summary>
    public static void Info(string message)
    {
        Ecrire("INFO", message, null);
    }

    /// <summary>
    /// Enregistre un message d'erreur avec l'exception complète si fournie.
    /// </summary>
    public static void Erreur(string message, Exception? ex = null)
    {
        Ecrire("ERREUR", message, ex);
    }

    private static void Ecrire(string niveau, string message, Exception? ex)
    {
        try
        {
            var dossier = Path.Combine(AppContext.BaseDirectory, "logs");
            Directory.CreateDirectory(dossier);

            var nomFichier = $"laundrypress-{DateTime.Now:yyyyMMdd}.log";
            var chemin = Path.Combine(dossier, nomFichier);

            var horodatage = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            var ligne = $"[{horodatage}] [{niveau}] {Rediger(message)}";

            if (ex is not null)
                ligne += $"{Environment.NewLine}  Exception : {Rediger(ex.ToString())}";

            lock (_verrou)
            {
                using var flux = new FileStream(chemin, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
                using var writer = new StreamWriter(flux);
                writer.WriteLine(ligne);
                writer.Flush();
                flux.Flush(flushToDisk: true);
            }
        }
        catch
        {
            // On avale l'exception volontairement : un journal en panne
            // ne doit jamais faire planter l'application.
        }
    }

    // Le journal est synchrone pour conserver les incidents fatals, tout en retirant les secrets potentiellement présents dans un message tiers.
    private static string Rediger(string valeur)
    {
        // Retire les secrets et les chaînes de connexion des messages/exception tiers.
        valeur = Regex.Replace(valeur, @"(?i)\b(password|pwd|mot_de_passe)\s*=\s*([^;\r\n]+)", "$1=[REDACTED]");
        return Regex.Replace(valeur,
            @"(?i)(Host|Server|Data Source)\s*=\s*[^;\r\n]+;(?:[^\r\n]*?(?:Password|Pwd)\s*=\s*[^;\r\n]+;?[^\r\n]*)?",
            "[CONNECTION STRING REDACTED]");
    }
}
