using System.Net.Http.Headers;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.IO;
using Laundrypress.App.Models;
using Laundrypress.App.Services;
using Laundrypress.App.Helpers;

namespace Laundrypress.App.Services.Messagerie;

public sealed class WhatsAppApiService : IMessagerieWhatsApp
{
    private readonly HttpClient _http;
    private readonly ConfigurationWhatsApp _config;
    public WhatsAppApiService(HttpClient http, ConfigurationWhatsApp config)
    { _http = http; _http.Timeout = TimeSpan.FromSeconds(20); _config = config; }

    public async Task<ResultatEnvoi> EnvoyerFactureAsync(DestinataireWhatsApp d, string ticket, byte[] pdf, string nomFichier, ValeursMessage valeurs, CancellationToken ct = default)
    {
        var media = await TeleverserAsync(pdf, nomFichier, ct).ConfigureAwait(false);
        if (media.Id is null) return media.Resultat!;
        return await EnvoyerModeleAsync(d, _config.ModeleRecu,
            [valeurs.Client, ticket, valeurs.DatePrevue, valeurs.Pressing], media.Id, nomFichier, ct).ConfigureAwait(false);
    }
    public async Task<ResultatEnvoi> EnvoyerRappelAsync(DestinataireWhatsApp d, string ticket, byte[] pdf, string nomFichier, ValeursMessage valeurs, CancellationToken ct = default)
    {
        var media=await TeleverserAsync(pdf,nomFichier,ct).ConfigureAwait(false);
        if(media.Id is null)return media.Resultat!;
        var resultat=await EnvoyerModeleAsync(d,_config.ModeleRappel,
            [valeurs.Client,ticket,valeurs.Jours,valeurs.Pressing],media.Id,nomFichier,ct).ConfigureAwait(false);
        return resultat.Succes ? resultat with { Message="Rappel WhatsApp envoyé avec le reçu PDF." } : resultat;
    }
    public async Task<ResultatEnvoi> EnvoyerAvisPretAsync(DestinataireWhatsApp d,string ticket,byte[] pdf,string nomFichier,ValeursMessage valeurs,CancellationToken ct=default)
    {
        var media=await TeleverserAsync(pdf,nomFichier,ct).ConfigureAwait(false);
        if(media.Id is null)return media.Resultat!;
        var resultat=await EnvoyerModeleAsync(d,_config.ModelePret,[valeurs.Client,ticket,valeurs.Pressing],media.Id,nomFichier,ct).ConfigureAwait(false);
        return resultat.Succes ? resultat with {Message="Avis de disponibilité envoyé avec le reçu PDF."} : resultat;
    }

    public Task<ResultatEnvoi> TesterAsync(string telephone,CancellationToken ct=default)
        => EnvoyerModeleBrutAsync(telephone,"hello_world","en_US",ct);

    private async Task<ResultatEnvoi> EnvoyerModeleBrutAsync(string telephone,string nom,string langue,CancellationToken ct)
    {
        try
        {
            var tel=TelephoneHelper.Normaliser(telephone); if(!tel.Valide||tel.Valeur is null)return new(false,"Echec","Téléphone invalide.");
            var numero=string.Concat(tel.Valeur.Where(char.IsDigit));
            var body=new{messaging_product="whatsapp",to=numero,type="template",template=new{name=nom,language=new{code=langue}}};
            using var req=Requete($"{_config.IdNumero}/messages");req.Content=new StringContent(JsonSerializer.Serialize(body),Encoding.UTF8,"application/json");
            using var rep=await _http.SendAsync(req,ct).ConfigureAwait(false);var json=await rep.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            return rep.IsSuccessStatusCode?new(true,"Envoye","Message de test envoyé."):Echec(json);
        }
        catch(Exception ex){Journal.Erreur($"Échec du test WhatsApp ({ex.GetType().Name})");return ErreurReseau(ex);}
    }

    private async Task<(string? Id, ResultatEnvoi? Resultat)> TeleverserAsync(byte[] pdf, string nom, CancellationToken ct)
    {
        try
        {
            using var contenu = new MultipartFormDataContent();
            contenu.Add(new StringContent("whatsapp"), "messaging_product"); contenu.Add(new StringContent("application/pdf"), "type");
            var fichier = new ByteArrayContent(pdf); fichier.Headers.ContentType = new MediaTypeHeaderValue("application/pdf"); contenu.Add(fichier, "file", Path.GetFileName(nom));
            using var req = Requete($"{_config.IdNumero}/media"); req.Content = contenu;
            using var rep = await _http.SendAsync(req, ct).ConfigureAwait(false); var json = await rep.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            if (!rep.IsSuccessStatusCode) return (null, Echec(json));
            var id = JsonDocument.Parse(json).RootElement.TryGetProperty("id", out var value) ? value.GetString() : null;
            return id is null ? (null, new(false, "Echec", "Réponse WhatsApp inattendue : média sans identifiant.")) : (id, null);
        }
        catch (Exception ex) { Journal.Erreur($"Échec de téléversement WhatsApp ({ex.GetType().Name})"); return (null, ErreurReseau(ex)); }
    }
    private async Task<ResultatEnvoi> EnvoyerModeleAsync(DestinataireWhatsApp d, string nomModele, string[] textes, string? mediaId, string? nomFichier, CancellationToken ct)
    {
        try
        {
            var telephone = TelephoneHelper.Normaliser(d.Telephone);
            if (!telephone.Valide || telephone.Valeur is null) return new(false, "Echec", "Téléphone invalide.");
            var numero = string.Concat(telephone.Valeur.Where(char.IsDigit));
            var parameters = new List<object>();
            object header = mediaId is null ? new { } : new { type = "header", parameters = new[] { new { type = "document", document = new { id = mediaId, filename = Path.GetFileName(nomFichier) } } } };
            if (mediaId is not null) parameters.Add(header);
            parameters.Add(new { type = "body", parameters = textes.Select(t => new { type = "text", text = t }).ToArray() });
            var corps = new { messaging_product = "whatsapp", to = numero, type = "template", template = new { name = nomModele, language = new { code = _config.Langue }, components = parameters } };
            using var req = Requete($"{_config.IdNumero}/messages"); req.Content = new StringContent(JsonSerializer.Serialize(corps), Encoding.UTF8, "application/json");
            using var rep = await _http.SendAsync(req, ct).ConfigureAwait(false); var json = await rep.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            return rep.IsSuccessStatusCode ? new(true, "Envoye", "Message WhatsApp envoyé.") : Echec(json);
        }
        catch (Exception ex) { Journal.Erreur($"Échec d'envoi WhatsApp ({ex.GetType().Name})"); return ErreurReseau(ex); }
    }
    private HttpRequestMessage Requete(string chemin)
    {
        var uri = new Uri($"https://graph.facebook.com/{_config.VersionApi}/{_config.IdNumero}/{chemin.Split('/').Last()}");
        var req = new HttpRequestMessage(HttpMethod.Post, uri); req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _config.Jeton); return req;
    }
    private static ResultatEnvoi Echec(string json)
    {
        var code = ErreurWhatsAppHelper.ExtraireCode(json); var message = ErreurWhatsAppHelper.Traduire(code);
        // Le contenu brut peut répéter des données d'accès : ne jamais le journaliser.
        Journal.Erreur($"Échec API WhatsApp, HTTP {code?.ToString() ?? "inconnu"}.");
        return new(false, "Echec", message);
    }
    private static ResultatEnvoi ErreurReseau(Exception ex) => new(false, "Echec", ex is TaskCanceledException ? "Le délai d'envoi WhatsApp a expiré." : ErreurWhatsAppHelper.Traduire(null));
}
