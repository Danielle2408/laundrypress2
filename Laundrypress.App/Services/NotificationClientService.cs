using Laundrypress.App.Data;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Services.Messagerie;

namespace Laundrypress.App.Services;

public sealed class NotificationClientService
{
    private readonly Func<TimeSpan,CancellationToken,Task> _attendre;
    private readonly INotificationRepository _notifications;
    private readonly IClientRepository _clients; private readonly FactureService _factures;
    private readonly IParametresService _parametres; private readonly IMessagerieWhatsAppFactory _messagerie;
    private readonly Func<bool> _autorise; private readonly Func<int?> _utilisateurId; private readonly Func<DateTime> _maintenant;
    private readonly Func<int,Task<ResultatOperation<DetailCommande?>>> _obtenirDetail;
    private readonly Func<int,Task<ResultatOperation<FichierFacture?>>> _genererPdf;
    private readonly Func<ConfigurationWhatsApp> _configuration;
    public NotificationClientService(INotificationRepository notifications, IClientRepository clients,
        FactureService factures, IParametresService parametres, IMessagerieWhatsAppFactory messagerie,
        Func<bool> autorise, Func<int?> utilisateurId, Func<DateTime>? maintenant = null,
        Func<int,Task<ResultatOperation<DetailCommande?>>>? obtenirDetail = null,
        Func<int,Task<ResultatOperation<FichierFacture?>>>? genererPdf = null,
        Func<ConfigurationWhatsApp>? configuration = null,
        Func<TimeSpan,CancellationToken,Task>? attendre = null)
    { _notifications=notifications; _clients=clients; _factures=factures; _parametres=parametres; _messagerie=messagerie; _autorise=autorise; _utilisateurId=utilisateurId; _maintenant=maintenant??(()=>DateTime.Now); _obtenirDetail=obtenirDetail??(id=>App.Commandes.ObtenirDetailAsync(id)); _genererPdf=genererPdf??(factures is null ? _=>Task.FromResult(new ResultatOperation<FichierFacture?>(false,"Génération de facture indisponible.")) : factures.GenererPdfAsync); _configuration=configuration??App.Config.ObtenirWhatsApp; _attendre=attendre??Task.Delay; }
    public IReadOnlyList<NotificationClient> ObtenirHistorique(int commandeId) => _notifications.ObtenirParCommande(commandeId);
    public IReadOnlyList<CandidatRappel> ObtenirRappelsAEnvoyer() => _notifications.ObtenirCandidats();
    public Task<ResultatEnvoi> EnvoyerFactureAsync(int commandeId, CancellationToken ct = default) => EnvoyerAsync(commandeId, false, ct);
    public Task<ResultatEnvoi> EnvoyerRappelAsync(int commandeId, CancellationToken ct = default) => EnvoyerAsync(commandeId, true, ct);
    public Task<ResultatEnvoi> EnvoyerAvisPretAsync(int commandeId,CancellationToken ct=default)=>EnvoyerAsync(commandeId,false,ct,true);

    public async Task<ResultatEnvoiLot> EnvoyerRappelsAsync(IEnumerable<int> commandes, Action<ProgressionEnvoiRappels>? progression = null, CancellationToken ct = default)
    {
        var ids=commandes.Distinct().ToArray(); var resultat=new ResultatEnvoiLot(ids.Length);
        if(!_autorise()) return resultat with { Refuses=ids.Length };
        IReadOnlyList<CandidatRappel> candidats;
        try { candidats=_notifications.ObtenirCandidats(); }
        catch(Exception ex) { Journal.Erreur("Impossible de charger les rappels pour l'envoi groupé",ex); return resultat with { Echecs=ids.Length }; }
        for(var i=0;i<ids.Length;i++)
        {
            ct.ThrowIfCancellationRequested();
            var candidat=candidats.FirstOrDefault(x=>x.CommandeId==ids[i]);
            var evaluation=candidat is null ? new EvaluationRappel(false,"Candidat introuvable.") : RegleRappel.Evaluer(StatutCommande.Pret,candidat.DatePret,_maintenant(),candidat.NombreRappels,candidat.DernierRappel,_parametres.Courants,candidat.AccepteWhatsApp,TelephoneHelper.Normaliser(candidat.Telephone).Valide);
            if(!evaluation.Eligible) { resultat=resultat with { Ignores=resultat.Ignores+1 }; progression?.Invoke(new(i+1,ids.Length,ids[i],resultat)); continue; }
            var envoi=await EnvoyerRappelAsync(ids[i],ct).ConfigureAwait(false);
            resultat=envoi.Statut switch { "Envoye"=>resultat with { Envoyes=resultat.Envoyes+1 }, "Prepare"=>resultat with { Prepares=resultat.Prepares+1 }, _=>resultat with { Echecs=resultat.Echecs+1 } };
            progression?.Invoke(new(i+1,ids.Length,ids[i],resultat));
            if(i<ids.Length-1) await _attendre(TimeSpan.FromMilliseconds(400),ct).ConfigureAwait(false);
        }
        return resultat;
    }

    private async Task<ResultatEnvoi> EnvoyerAsync(int commandeId, bool rappel, CancellationToken ct,bool avisPret=false)
    {
        var canal = _configuration().Mode.ToString();
        int clientId = 0;
        try
        {
            if (!_autorise()) return new(false,"Echec","Accès refusé.");
            var detail = await _obtenirDetail(commandeId).ConfigureAwait(false);
            if (!detail.Succes || detail.Valeur is null) return new(false,"Echec",detail.Message);
            var commande = detail.Valeur.Commande; clientId=commande.ClientId;
            if(avisPret&&commande.Statut!=StatutCommande.Pret)return new(false,"Echec","La commande doit être prête avant l'envoi de l'avis.");
            var client = _clients.ObtenirParId(clientId);
            if (client is null || !client.AccepteWhatsApp) return Enregistrer(clientId,commandeId,rappel,avisPret,canal,"Echec","Ce client n'a pas accepté de recevoir des messages WhatsApp.");
            var tel = TelephoneHelper.Normaliser(client.Telephone);
            if (!tel.Valide) return Enregistrer(clientId,commandeId,rappel,avisPret,canal,"Echec","Téléphone invalide.");
            if (rappel)
            {
                var candidat = _notifications.ObtenirCandidats().FirstOrDefault(x=>x.CommandeId==commandeId);
                var eval = candidat is null ? new EvaluationRappel(false,"La commande n'est pas prête.") : RegleRappel.Evaluer(StatutCommande.Pret,candidat.DatePret,_maintenant(),candidat.NombreRappels,candidat.DernierRappel,_parametres.Courants,client.AccepteWhatsApp,tel.Valide);
                if (!eval.Eligible) return Enregistrer(clientId,commandeId,true,false,canal,"Echec",eval.Raison);
            }
            var valeurs = new ValeursMessage(client.Nom,commande.NumeroTicket,FormatDate.Court(commande.DatePrevue),"0","laundrypress",_parametres.Courants.Adresse,_parametres.Courants.Telephone);
            var pdf=await _genererPdf(commandeId).ConfigureAwait(false);
            if(!pdf.Succes||pdf.Valeur is null)return Enregistrer(clientId,commandeId,rappel,avisPret,canal,"Echec",$"Impossible de générer le reçu PDF : {pdf.Message}");
            var messagerie=_messagerie.Creer();
            var resultat=avisPret
                ? await messagerie.EnvoyerAvisPretAsync(new(client.Telephone,client.Nom),commande.NumeroTicket,pdf.Valeur.Octets,pdf.Valeur.NomFichier,valeurs,ct).ConfigureAwait(false)
                : rappel
                    ? await messagerie.EnvoyerRappelAsync(new(client.Telephone,client.Nom),commande.NumeroTicket,pdf.Valeur.Octets,pdf.Valeur.NomFichier,valeurs,ct).ConfigureAwait(false)
                    : await messagerie.EnvoyerFactureAsync(new(client.Telephone,client.Nom),commande.NumeroTicket,pdf.Valeur.Octets,pdf.Valeur.NomFichier,valeurs,ct).ConfigureAwait(false);
            return Enregistrer(clientId,commandeId,rappel,avisPret,canal,resultat.Statut,resultat.Message,resultat.Succes);
        }
        catch(Exception ex)
        {
            Journal.Erreur("Échec du service de notification WhatsApp",ex);
            return clientId>0 ? Enregistrer(clientId,commandeId,rappel,avisPret,canal,"Echec",ErreurBaseHelper.Message(ex)) : new(false,"Echec",ErreurBaseHelper.Message(ex));
        }
    }
    private ResultatEnvoi Enregistrer(int clientId,int commandeId,bool rappel,bool avisPret,string canal,string statut,string message,bool succes=false)
    {
        if(clientId>0) _notifications.Enregistrer(new NotificationClient{CommandeId=commandeId,ClientId=clientId,Type=avisPret?"Pret":rappel?"Rappel":"Recu",Canal=canal,Statut=statut,Detail=message,UtilisateurId=_utilisateurId()});
        return new(succes || statut=="Prepare" || statut=="Envoye",statut,message);
    }
}

public sealed record ResultatEnvoiLot(int Total,int Envoyes=0,int Prepares=0,int Ignores=0,int Echecs=0,int Refuses=0);
public sealed record ProgressionEnvoiRappels(int Traites,int Total,int CommandeId,ResultatEnvoiLot Resultat);
