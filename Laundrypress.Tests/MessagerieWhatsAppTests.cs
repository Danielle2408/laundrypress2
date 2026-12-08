using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Services.Messagerie;
using System.Net;
using System.Net.Http;
using System.Text.Json;

namespace Laundrypress.Tests;

public class MessagerieWhatsAppTests
{
    [Fact]
    public void GabaritMessage_RemplaceTousLesMarqueursEtNormaliseLesLignes()
    {
        var valeurs=new ValeursMessage("Awa Mbarga","LP-42","07/12/2026","2","laundrypress","Rue de l'Église","+237 677 123 456");
        var texte=GabaritMessage.Remplir("{client} {ticket} {date_prevue} {jours} {pressing} {adresse} {telephone}\n",valeurs);
        Assert.Equal("Awa Mbarga LP-42 07/12/2026 2 laundrypress Rue de l'Église +237 677 123 456",texte);
    }

    [Fact]
    public void GabaritMessage_MarqueurSansValeurEstVide()
    {
        var texte=GabaritMessage.Remplir("Bonjour {client} {telephone}",new ValeursMessage("Client","T1","","","P","A",""));
        Assert.Equal("Bonjour Client",texte);
    }

    [Theory]
    [InlineData(StatutCommande.EnTraitement, 0, true, true, false)]
    [InlineData(StatutCommande.Pret, 1, true, true, false)]
    [InlineData(StatutCommande.Pret, 2, true, true, true)]
    [InlineData(StatutCommande.Pret, 4, false, true, false)]
    [InlineData(StatutCommande.Pret, 4, true, false, false)]
    public void RegleRappel_EvalueLesConditionsPrincipales(StatutCommande statut,int jours,bool consentement,bool telephone,bool attendu)
    {
        var maintenant=new DateTime(2026,12,7); var p=new ParametresPressing();
        var resultat=RegleRappel.Evaluer(statut,maintenant.AddDays(-jours),maintenant,0,null,p,consentement,telephone);
        Assert.Equal(attendu,resultat.Eligible);
    }

    [Fact]
    public void RegleRappel_PrepareCompteCommeRappelEtRespecteIntervalle()
    {
        var maintenant=new DateTime(2026,12,7); var p=new ParametresPressing();
        var resultat=RegleRappel.Evaluer(StatutCommande.Pret,maintenant.AddDays(-10),maintenant,1,maintenant.AddDays(-1),p,true,true);
        Assert.False(resultat.Eligible); Assert.Contains("Dernier rappel",resultat.Raison);
    }

    [Fact]
    public async Task WhatsAppLien_PrepareUnLienSansPretendreAvoirEnvoye()
    {
        Uri? obtenu=null; string? copie=null; var chemin=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".pdf");
        try
        {
            var service=new WhatsAppLienService(ouvrir:u=>obtenu=u,copierFichier:f=>copie=f,cheminTemporaire:_=>chemin);
            var r=await service.EnvoyerRappelAsync(new DestinataireWhatsApp("+237677123456","Awa"),"T1",[1,2,3],"recu.pdf",new ValeursMessage("Awa","T1","","","Pressing","","" ));
            Assert.True(r.Succes); Assert.Equal("Prepare",r.Statut); Assert.Contains("PDF",r.Message,StringComparison.OrdinalIgnoreCase);
            Assert.NotNull(obtenu); Assert.Equal("wa.me",obtenu!.Host); Assert.Contains("237677123456",obtenu.AbsoluteUri);
            Assert.Equal(chemin,copie); Assert.Equal(new byte[]{1,2,3},await File.ReadAllBytesAsync(chemin));
        }
        finally { if(File.Exists(chemin))File.Delete(chemin); }
    }

    [Fact]
    public void ConfigurationWhatsApp_MasqueLeJetonDansToString()
    {
        var c=new ConfigurationWhatsApp{Jeton="secret-token"};
        Assert.DoesNotContain("secret-token",c.ToString());
    }

    [Fact]
    public void ConfigurationWhatsApp_ValideLesChampsApiEtAccepteLesReglagesComplets()
    {
        var invalide=new ConfigurationWhatsApp{Mode=ModeWhatsApp.Api};
        var erreurs=invalide.Valider();
        Assert.Contains(nameof(ConfigurationWhatsApp.IdNumero),erreurs.Keys);
        Assert.Contains(nameof(ConfigurationWhatsApp.Jeton),erreurs.Keys);
        Assert.Contains(nameof(ConfigurationWhatsApp.Langue),erreurs.Keys);
        var valide=invalide with {IdNumero="123456",Jeton="token-test",VersionApi="v27.0",Langue="fr_FR",ModeleRecu="recu_approuve",ModeleRappel="rappel_approuve"};
        Assert.Empty(valide.Valider());
    }

    [Theory]
    [InlineData(400,"{\"error\":{\"code\":131026}}","numéro WhatsApp")]
    [InlineData(401,"{\"error\":{\"code\":190}}","jeton WhatsApp")]
    [InlineData(429,"{\"error\":{\"code\":130429}}","limite d'envoi")]
    public async Task WhatsAppApi_TraduitLesErreursHttpSansExposerLeJeton(int status,string json,string attendu)
    {
        using var http=new HttpClient(new HandlerReponses(((HttpStatusCode)status,json)));
        var api=new WhatsAppApiService(http,new ConfigurationWhatsApp{IdNumero="numero-test",Jeton="secret-a-masquer"});
        var resultat=await api.EnvoyerRappelAsync(new("+237677123456","Awa"),"LP-4",[1],"recu.pdf",new("Awa","LP-4","","3","Pressing","",""));
        Assert.False(resultat.Succes); Assert.Contains(attendu,resultat.Message,StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("secret-a-masquer",resultat.Message);
    }

    [Fact]
    public async Task WhatsAppApi_EchecTeleversementNessaiePasDenVoyerLeModele()
    {
        var handler=new HandlerReponses((HttpStatusCode.BadRequest,"{\"error\":{\"code\":132001}}"));
        using var http=new HttpClient(handler); var api=new WhatsAppApiService(http,new ConfigurationWhatsApp{IdNumero="numero-test",Jeton="test"});
        var resultat=await api.EnvoyerFactureAsync(new("+237677123456","Awa"),"LP-4",[1],"f.pdf",new("Awa","LP-4","","","P","",""));
        Assert.False(resultat.Succes); Assert.Equal(1,handler.Requetes);
    }

    [Fact]
    public async Task WhatsAppApi_TeleversePuisEnvoieLeModeleAvecSesParametres()
    {
        var handler=new FauxHandler(); using var http=new HttpClient(handler);
        var api=new WhatsAppApiService(http,new ConfigurationWhatsApp{Mode=ModeWhatsApp.Api,IdNumero="numero-test",Jeton="secret-test"});
        var resultat=await api.EnvoyerFactureAsync(new("+237677123456","Awa"),"LP-17",[1,2,3],"facture.pdf",new("Awa","LP-17","08/12/2026","2","Pressing","Adresse","Téléphone"));
        Assert.True(resultat.Succes); Assert.Equal(2,handler.Requetes.Count);
        Assert.EndsWith("/numero-test/media",handler.Requetes[0].Uri!.AbsolutePath);
        Assert.EndsWith("/numero-test/messages",handler.Requetes[1].Uri!.AbsolutePath);
        Assert.All(handler.Requetes,r=>Assert.Equal("Bearer secret-test",r.Authorization));
        Assert.Contains("facture.pdf",handler.Requetes[0].Contenu);
        using var json=JsonDocument.Parse(handler.Requetes[1].Contenu);
        var composants=json.RootElement.GetProperty("template").GetProperty("components");
        Assert.Equal("document",composants[0].GetProperty("parameters")[0].GetProperty("type").GetString());
        var textes=composants[1].GetProperty("parameters").EnumerateArray().Select(x=>x.GetProperty("text").GetString()??string.Empty).ToArray();
        Assert.Equal(["Awa","LP-17","08/12/2026","Pressing"],textes);
    }

    [Fact]
    public async Task WhatsAppApi_RappelTeleverseEtJointLeRecuPdfAuModele()
    {
        var handler=new FauxHandler(); using var http=new HttpClient(handler);
        var api=new WhatsAppApiService(http,new ConfigurationWhatsApp{Mode=ModeWhatsApp.Api,IdNumero="numero-test",Jeton="secret-test",ModeleRappel="rappel_test"});
        var resultat=await api.EnvoyerRappelAsync(new("+237677123456","Awa"),"LP-8",[4,5],"recu.pdf",new("Awa","LP-8","","5","Pressing","",""));
        Assert.True(resultat.Succes); Assert.Equal(2,handler.Requetes.Count);
        Assert.EndsWith("/media",handler.Requetes[0].Uri!.AbsolutePath);
        using var json=JsonDocument.Parse(handler.Requetes[1].Contenu);
        Assert.Equal("rappel_test",json.RootElement.GetProperty("template").GetProperty("name").GetString());
        Assert.Equal("document",json.RootElement.GetProperty("template").GetProperty("components")[0].GetProperty("parameters")[0].GetProperty("type").GetString());
    }

    [Fact]
    public async Task WhatsAppApi_AvisPretJointLeRecuAuModelePret()
    {
        var handler=new FauxHandler();using var http=new HttpClient(handler);
        var api=new WhatsAppApiService(http,new ConfigurationWhatsApp{IdNumero="id-test",Jeton="token-test",ModelePret="pret_laundrypress"});
        var resultat=await api.EnvoyerAvisPretAsync(new("+237677123456","Awa"),"LP-9",[8,9],"recu.pdf",new("Awa","LP-9","","","laundrypress","",""));
        Assert.True(resultat.Succes);Assert.Contains("reçu PDF",resultat.Message,StringComparison.OrdinalIgnoreCase);Assert.Equal(2,handler.Requetes.Count);
        using var json=JsonDocument.Parse(handler.Requetes[1].Contenu);
        Assert.Equal("pret_laundrypress",json.RootElement.GetProperty("template").GetProperty("name").GetString());
        Assert.Equal("document",json.RootElement.GetProperty("template").GetProperty("components")[0].GetProperty("parameters")[0].GetProperty("type").GetString());
    }

    [Theory]
    [InlineData(190,"jeton WhatsApp est expiré")]
    [InlineData(131030,"pas autorisé en mode test")]
    [InlineData(131026,"numéro WhatsApp est introuvable")]
    [InlineData(132001,"modèle WhatsApp")]
    [InlineData(131047,"24 heures")]
    [InlineData(130429,"limite d'envoi")]
    public void ErreurWhatsAppHelper_TraduitLesCodes(int code,string attendu)
        => Assert.Contains(attendu,ErreurWhatsAppHelper.Traduire(code),StringComparison.OrdinalIgnoreCase);

    private sealed class FauxHandler : HttpMessageHandler
    {
        public List<(Uri? Uri,string Authorization,string Contenu)> Requetes { get; }=[];
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken cancellationToken)
        {
            var contenu=await request.Content!.ReadAsStringAsync(cancellationToken);
            Requetes.Add((request.RequestUri,request.Headers.Authorization?.ToString()??string.Empty,contenu));
            var json=Requetes.Count==1?"{\"id\":\"media-test\"}":"{\"messages\":[{\"id\":\"message-test\"}]}";
            return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(json)};
        }
    }

    private sealed class HandlerReponses(params (HttpStatusCode Status,string Json)[] reponses) : HttpMessageHandler
    {
        private readonly Queue<(HttpStatusCode Status,string Json)> _reponses=new(reponses);
        public int Requetes {get;private set;}
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken cancellationToken)
        {
            Requetes++; var r=_reponses.Dequeue(); return Task.FromResult(new HttpResponseMessage(r.Status){Content=new StringContent(r.Json)});
        }
    }
}
