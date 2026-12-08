using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Laundrypress.App.Helpers;

namespace Laundrypress.App.Services;

/// <summary>Persiste uniquement l'identifiant, jamais un secret d'authentification.</summary>
public sealed class PreferencesLocales
{
    private readonly string _chemin;
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    public PreferencesLocales(string? chemin = null)
    {
        _chemin = chemin ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Laundrypress", "preferences.json");
    }

    public string LireDernierIdentifiant()
    {
        try
        {
            if (!File.Exists(_chemin)) return string.Empty;
            var preferences = JsonSerializer.Deserialize<Preferences>(File.ReadAllText(_chemin));
            return preferences?.DernierIdentifiant ?? string.Empty;
        }
        catch (Exception ex)
        {
            Journal.Erreur("Impossible de lire les préférences locales", ex);
            return string.Empty;
        }
    }

    public void EnregistrerDernierIdentifiant(string? identifiant)
    {
        try
        {
            var dossier = Path.GetDirectoryName(_chemin);
            if (!string.IsNullOrWhiteSpace(dossier)) Directory.CreateDirectory(dossier);
            var preferences = new Preferences { DernierIdentifiant = identifiant ?? string.Empty };
            File.WriteAllText(_chemin, JsonSerializer.Serialize(preferences, Options));
        }
        catch (Exception ex)
        {
            Journal.Erreur("Impossible d'enregistrer les préférences locales", ex);
        }
    }

    public void EffacerDernierIdentifiant() => EnregistrerDernierIdentifiant(string.Empty);

    public int? LireCameraIndex()
    {
        try { return File.Exists(_chemin) ? JsonSerializer.Deserialize<Preferences>(File.ReadAllText(_chemin))?.CameraIndex : null; }
        catch (Exception ex) { Journal.Erreur("Impossible de lire la préférence de caméra", ex); return null; }
    }

    public void EnregistrerCameraIndex(int? index)
    {
        try
        {
            var dossier = Path.GetDirectoryName(_chemin); if (!string.IsNullOrWhiteSpace(dossier)) Directory.CreateDirectory(dossier);
            var existant = File.Exists(_chemin) ? JsonSerializer.Deserialize<Preferences>(File.ReadAllText(_chemin)) : null;
            var preferences = new Preferences { DernierIdentifiant = existant?.DernierIdentifiant ?? string.Empty, CameraIndex = index };
            File.WriteAllText(_chemin, JsonSerializer.Serialize(preferences, Options));
        }
        catch (Exception ex) { Journal.Erreur("Impossible d'enregistrer la préférence de caméra", ex); }
    }

    private sealed class Preferences
    {
        [JsonPropertyName("DernierIdentifiant")]
        public string DernierIdentifiant { get; init; } = string.Empty;
        [JsonPropertyName("CameraIndex")]
        public int? CameraIndex { get; init; }
    }
}
