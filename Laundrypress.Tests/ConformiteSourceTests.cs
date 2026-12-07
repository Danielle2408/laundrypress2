using System.Text.RegularExpressions;

namespace Laundrypress.Tests;

public sealed class ConformiteSourceTests
{
    private static readonly HashSet<string> FichiersCouleursAutorises = new(StringComparer.OrdinalIgnoreCase)
    {
        // Centralise les statuts métier pour éviter de dupliquer leurs couleurs.
        "Helpers/CouleursStatut.cs",
        // Ces fichiers contiennent les algorithmes de contrôle et la palette dérivée.
        "Helpers/ContrastHelper.cs",
        "Helpers/PaletteAccessibilite.cs",
        // La palette du PDF est isolée pour rester cohérente avec Couleurs.xaml malgré l'API hexadécimale de QuestPDF.
        "Services/Pdf/CouleursPdf.cs",
        // Les documents imprimés sont volontairement en noir et blanc.
        "Services/TicketService.cs",
        "Services/RecuService.cs"
    };

    [Fact]
    public void CouleursSontCentralisees()
    {
        var violations = new List<string>();
        foreach (var fichier in FichiersSource())
        {
            var relatif = Relatif(fichier);
            var contenu = File.ReadAllText(fichier);
            if (Path.GetExtension(fichier).Equals(".xaml", StringComparison.OrdinalIgnoreCase)
                && !relatif.StartsWith("Resources/", StringComparison.OrdinalIgnoreCase))
                AjouterCorrespondances(violations, fichier, contenu, new Regex("#(?:[0-9A-Fa-f]{3}|[0-9A-Fa-f]{6}|[0-9A-Fa-f]{8})\\b"), "Code couleur hors Resources");

            if (Path.GetExtension(fichier).Equals(".cs", StringComparison.OrdinalIgnoreCase)
                && !FichiersCouleursAutorises.Contains(relatif))
                AjouterCorrespondances(violations, fichier, contenu, new Regex("#[0-9A-Fa-f]{6}\\b"), "Couleur hexadécimale hors fichier autorisé");
        }

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void AppelsMessageBoxSontInterdits()
    {
        var violations = FichiersSource(".cs")
            .SelectMany(f => Trouver(f, File.ReadAllText(f), new Regex(@"\bMessageBox\s*\.\s*Show\s*\("), "MessageBox.Show interdit"))
            .ToArray();
        Assert.True(violations.Length == 0, string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void PackagesAppSontDansLaListeAutorisee()
    {
        var document = System.Xml.Linq.XDocument.Load(Path.Combine(RacineDepot.Trouver(), "Laundrypress.App", "Laundrypress.App.csproj"));
        var packages = document.Descendants("PackageReference").Select(x => (string?)x.Attribute("Include")).Where(x => x is not null).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.Equal(new[] { "BCrypt.Net-Next", "Dapper", "Npgsql", "OpenCvSharp4", "OpenCvSharp4.WpfExtensions", "OpenCvSharp4.runtime.win", "QRCoder", "QuestPDF" }.OrderBy(x => x), packages.OrderBy(x => x));
    }

    [Fact]
    public void JournalNeJournalisePasDeSecretQr()
    {
        var violations = FichiersSource(".cs").SelectMany(f => Regex.Matches(File.ReadAllText(f), @"Journal\.(?:Erreur|Info|Avertissement)\s*\([^;\r\n]*", RegexOptions.IgnoreCase)
            .Select(m => (fichier: f, match: m)))
            .Where(x => Regex.IsMatch(x.match.Value, "secret|jeton", RegexOptions.IgnoreCase))
            .Select(x => $"{Relatif(x.fichier)}:{x.match.Value}").ToArray();
        Assert.Empty(violations);
    }

    [Fact]
    public void DepotsUtilisentLaFabriqueDeConnexionDejaOuverte()
    {
        var repertoire = Path.Combine(RacineDepot.Trouver(), "Laundrypress.App", "Data");
        var violations = Directory.EnumerateFiles(repertoire, "*Repository.cs")
            .Where(f => !Path.GetFileName(f).Equals("DbConnectionFactory.cs", StringComparison.OrdinalIgnoreCase))
            .SelectMany(f => Regex.Matches(File.ReadAllText(f), @"_fabrique\.Creer\(\)")
                .Select(_ => $"{Path.GetFileName(f)}: utilise Creer() sans garantir l'ouverture"))
            .ToArray();
        Assert.Empty(violations);
    }

    [Fact]
    public void SourcesNeContiennentPasAdressesOuSecretsEnDur()
    {
        var violations = new List<string>();
        foreach (var fichier in FichiersSource(".cs", ".xaml", ".json"))
        {
            var contenu = File.ReadAllText(fichier);
            var relatif = Relatif(fichier);
            foreach (Match match in Regex.Matches(contenu, @"(?<![\d.])(?:\d{1,3}\.){3}\d{1,3}(?![\d.])"))
            {
                var ip = match.Value;
                var autorisee = ip is "127.0.0.1" or "0.0.0.0"
                    || relatif.Equals("Helpers/ReseauHelper.cs", StringComparison.OrdinalIgnoreCase)
                       && EstDansPlageTailscale(ip);
                if (!autorisee) AjouterLigne(violations, fichier, contenu, match.Index, $"Adresse IPv4 littérale interdite : {ip}");
            }
            AjouterCorrespondances(violations, fichier, contenu,
                new Regex("(?i)[\"'][^\"'\\r\\n]*?\\b(?:Password|Pwd)\\s*="), "Clé de mot de passe littérale interdite");
        }

        foreach (var fichier in FichiersSource(".cs", ".xaml", ".json"))
        {
            var contenu = File.ReadAllText(fichier);
            foreach (Match match in Regex.Matches(contenu, "admin123", RegexOptions.IgnoreCase))
            {
                var relatif = Relatif(fichier);
                var ligne = contenu[..match.Index].Count(c => c == '\n') + 1;
                var commentaire = contenu.Split('\n').Skip(ligne - 2).Take(2).Any(x =>
                    x.Contains("mot de passe initial", StringComparison.OrdinalIgnoreCase)
                    && x.Contains("changement obligatoire", StringComparison.OrdinalIgnoreCase));
                if (!relatif.Equals("Data/DatabaseInitializer.cs", StringComparison.OrdinalIgnoreCase) || !commentaire)
                    AjouterLigne(violations, fichier, contenu, match.Index, "admin123 est réservé au mot de passe initial avec commentaire de sécurité");
            }
        }

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void AucunEmojiDansLeCodeEtLesVues()
    {
        var violations = new List<string>();
        foreach (var fichier in FichiersSource(".cs", ".xaml"))
        {
            var contenu = File.ReadAllText(fichier);
            var index = 0;
            foreach (var rune in contenu.EnumerateRunes())
            {
                var valeur = rune.Value;
                if (valeur is >= 0x1F300 and <= 0x1FAFF
                    or >= 0x2600 and <= 0x27BF
                    or 0x2B50 or 0x2B55 or 0xFE0F)
                    AjouterLigne(violations, fichier, contenu, index, $"Pictogramme/emoji U+{valeur:X} interdit");
                index += rune.Utf16SequenceLength;
            }
        }
        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void FichiersOutilsTemporairesSontProtegesEnDebug()
    {
        var violations = FichiersSource(".cs")
            .Where(f => File.ReadAllText(f).Contains("TEMPORAIRE", StringComparison.Ordinal)
                        && !Regex.IsMatch(File.ReadAllText(f), @"(?m)^\s*#if\s+DEBUG\b"))
            .Select(f => $"{Relatif(f)}: fichier contenant TEMPORAIRE sans directive #if DEBUG")
            .ToArray();
        Assert.True(violations.Length == 0, string.Join(Environment.NewLine, violations));
    }

    private static IEnumerable<string> FichiersSource(params string[] extensions)
    {
        var racine = RacineDepot.Trouver();
        return Directory.EnumerateFiles(Path.Combine(racine, "Laundrypress.App"), "*", SearchOption.AllDirectories)
            .Where(f => !f.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Any(d => d is "bin" or "obj" or "TestResults" || d.Length > 0 && d[0] == '.'))
            .Where(f => extensions.Length == 0 || extensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase));
    }

    private static string Relatif(string fichier) => Path.GetRelativePath(Path.Combine(RacineDepot.Trouver(), "Laundrypress.App"), fichier).Replace('\\', '/');

    private static bool EstDansPlageTailscale(string ip)
    {
        var octets = ip.Split('.').Select(byte.Parse).ToArray();
        var debut = new byte[] { 100, 64, 0, 0 };
        var fin = new byte[] { 100, 127, 255, 255 };
        return Comparer(octets, debut) >= 0 && Comparer(octets, fin) <= 0;
    }

    private static int Comparer(byte[] a, byte[] b)
    {
        for (var i = 0; i < a.Length; i++) if (a[i] != b[i]) return a[i].CompareTo(b[i]);
        return 0;
    }

    private static void AjouterCorrespondances(List<string> violations, string fichier, string contenu, Regex motif, string raison)
    {
        foreach (Match match in motif.Matches(contenu)) AjouterLigne(violations, fichier, contenu, match.Index, raison);
    }

    private static IEnumerable<string> Trouver(string fichier, string contenu, Regex motif, string raison)
    {
        return motif.Matches(contenu).Select(m => $"{Relatif(fichier)}:{contenu[..m.Index].Count(c => c == '\n') + 1}: {raison}: {Ligne(contenu, m.Index).Trim()}");
    }

    private static void AjouterLigne(List<string> violations, string fichier, string contenu, int index, string raison) =>
        violations.Add($"{Relatif(fichier)}:{contenu[..index].Count(c => c == '\n') + 1}: {raison}: {Ligne(contenu, index).Trim()}");

    private static string Ligne(string contenu, int index)
    {
        var debut = contenu.LastIndexOf('\n', Math.Max(0, index - 1));
        var fin = contenu.IndexOf('\n', index);
        return contenu[(debut + 1)..(fin < 0 ? contenu.Length : fin)];
    }
}

internal static class RacineDepot
{
    public static string Trouver()
    {
        // Ce dépôt utilise le format .slnx; .sln reste pris en charge sur les clones CI historiques.
        for (var dossier = new DirectoryInfo(AppContext.BaseDirectory); dossier is not null; dossier = dossier.Parent)
            if (File.Exists(Path.Combine(dossier.FullName, "Laundrypress.sln"))
                || File.Exists(Path.Combine(dossier.FullName, "Laundrypress.slnx"))) return dossier.FullName;
        throw new DirectoryNotFoundException($"Racine laundrypress introuvable depuis {AppContext.BaseDirectory} (Laundrypress.sln/.slnx attendu).");
    }
}
