using Laundrypress.App.Models;
using Laundrypress.App.Helpers;
using System.Net.Http;

namespace Laundrypress.App.Services.Messagerie;

public interface IMessagerieWhatsApp
{
    Task<ResultatEnvoi> EnvoyerFactureAsync(DestinataireWhatsApp destinataire, string ticket, byte[] pdf, string nomFichier, ValeursMessage valeurs, CancellationToken cancellationToken = default);
    Task<ResultatEnvoi> EnvoyerRappelAsync(DestinataireWhatsApp destinataire, string ticket, byte[] pdf, string nomFichier, ValeursMessage valeurs, CancellationToken cancellationToken = default);
    Task<ResultatEnvoi> EnvoyerAvisPretAsync(DestinataireWhatsApp destinataire, string ticket, byte[] pdf, string nomFichier, ValeursMessage valeurs, CancellationToken cancellationToken = default);
    Task<ResultatEnvoi> TesterAsync(string telephone, CancellationToken cancellationToken = default);
}

public interface IMessagerieWhatsAppFactory { IMessagerieWhatsApp Creer(); }

public sealed class MessagerieWhatsAppFactory(ConfigService config, HttpClient httpClient, IParametresService? parametres = null) : IMessagerieWhatsAppFactory
{
    public IMessagerieWhatsApp Creer()
    {
        var reglages=config.ObtenirWhatsApp();
        return reglages.Mode == ModeWhatsApp.Api
            ? new WhatsAppApiService(httpClient, reglages)
            : new WhatsAppLienService(modeleRecu:parametres?.Courants.ModeleMessageRecu,modeleRappel:parametres?.Courants.ModeleMessageRappel,modelePret:parametres?.Courants.ModeleMessagePret);
    }
}
