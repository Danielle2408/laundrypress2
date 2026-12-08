using System.Net.Http;
using System.Text.Json;

namespace Laundrypress.App.Helpers;

public static class ErreurWhatsAppHelper
{
    public static string Traduire(int? code) => code switch
    {
        190 => "Le jeton WhatsApp est expiré ou invalide.",
        131030 => "Ce destinataire n'est pas autorisé en mode test.",
        131026 => "Ce numéro WhatsApp est introuvable ou le message n'est pas délivrable.",
        132000 or 132001 or 132005 or 132012 or 132015 => "Le modèle WhatsApp est introuvable, non approuvé ou ses paramètres sont incorrects.",
        131047 => "La fenêtre de messagerie de 24 heures est expirée.",
        80007 or 130429 or 131056 => "La limite d'envoi WhatsApp est atteinte. Réessayez plus tard.",
        null => "Aucune connexion Internet ou délai de réponse dépassé.",
        _ => $"Envoi impossible (code {code}). Consultez le journal."
    };

    public static int? ExtraireCode(string contenu)
    {
        try { return JsonDocument.Parse(contenu).RootElement.GetProperty("error").GetProperty("code").GetInt32(); }
        catch { return null; }
    }
}
