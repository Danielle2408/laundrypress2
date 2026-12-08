using System.Diagnostics;
using System.IO;
using System.Windows;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Services;

namespace Laundrypress.App.Services.Messagerie;

/// <summary>Prépare un lien WhatsApp et, pour une facture, le PDF dans le presse-papiers.</summary>
public sealed class WhatsAppLienService : IMessagerieWhatsApp
{
    private readonly Action<Uri> _ouvrir;
    private readonly Action<string>? _copierFichier;
    private readonly Func<string, string> _cheminTemporaire;
    private readonly string _modeleRecu, _modeleRappel, _modelePret;
    public WhatsAppLienService(Action<Uri>? ouvrir = null, Action<string>? copierFichier = null, Func<string, string>? cheminTemporaire = null,string? modeleRecu=null,string? modeleRappel=null,string? modelePret=null)
    {
        _ouvrir = ouvrir ?? (uri => Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true }));
        _copierFichier = copierFichier ?? CopierFichier;
        _cheminTemporaire = cheminTemporaire is null ? new Func<string, string>(nom => Path.Combine(Path.GetTempPath(), "Laundrypress", nom)) : cheminTemporaire;
        _modeleRecu=modeleRecu??"Bonjour {client}, voici votre facture {ticket}. Prévue le {date_prevue}. {pressing}";
        _modeleRappel=modeleRappel??"Bonjour {client}, votre linge (ticket {ticket}) est prêt depuis {jours} jours. {pressing}, {adresse}, {telephone}";
        _modelePret=modelePret??"Bonjour {client}, votre commande {ticket} est prête à être retirée. {pressing}";
    }
    public async Task<ResultatEnvoi> EnvoyerRappelAsync(DestinataireWhatsApp d, string ticket, byte[] pdf, string nomFichier, ValeursMessage valeurs, CancellationToken ct = default)
    {
        try
        {
            var chemin=_cheminTemporaire(Path.GetFileName(nomFichier));
            Directory.CreateDirectory(Path.GetDirectoryName(chemin)!);
            await File.WriteAllBytesAsync(chemin,pdf,ct).ConfigureAwait(false);
            _copierFichier?.Invoke(chemin);
            return Preparer(d,GabaritMessage.Remplir(_modeleRappel,valeurs),"La conversation est ouverte : collez le reçu PDF avec Ctrl+V, puis vérifiez et envoyez le rappel.");
        }
        catch(Exception ex){Journal.Erreur("Préparation du reçu PDF pour le rappel WhatsApp impossible",ex);return new(false,"Echec","Impossible de préparer le reçu PDF pour WhatsApp.");}
    }
    public Task<ResultatEnvoi> TesterAsync(string telephone,CancellationToken ct=default)
        =>Task.FromResult(Preparer(new DestinataireWhatsApp(telephone,""),"Bonjour, ceci est un message de test Laundrypress.","La conversation de test est ouverte."));
    public async Task<ResultatEnvoi> EnvoyerAvisPretAsync(DestinataireWhatsApp d,string ticket,byte[] pdf,string nomFichier,ValeursMessage valeurs,CancellationToken ct=default)
    {
        try
        {
            var chemin=_cheminTemporaire(Path.GetFileName(nomFichier)); Directory.CreateDirectory(Path.GetDirectoryName(chemin)!);
            await File.WriteAllBytesAsync(chemin,pdf,ct).ConfigureAwait(false); _copierFichier?.Invoke(chemin);
            return Preparer(d,GabaritMessage.Remplir(_modelePret,valeurs),"La conversation est ouverte : collez le reçu PDF avec Ctrl+V, puis vérifiez et envoyez l'avis de disponibilité.");
        }
        catch(Exception ex){Journal.Erreur("Préparation du reçu PDF pour l'avis de disponibilité impossible",ex);return new(false,"Echec","Impossible de préparer le reçu PDF pour WhatsApp.");}
    }
    public async Task<ResultatEnvoi> EnvoyerFactureAsync(DestinataireWhatsApp d, string ticket, byte[] pdf, string nom, ValeursMessage valeurs, CancellationToken ct = default)
    {
        try
        {
            var chemin = _cheminTemporaire(Path.GetFileName(nom));
            Directory.CreateDirectory(Path.GetDirectoryName(chemin)!);
            await File.WriteAllBytesAsync(chemin, pdf, ct).ConfigureAwait(false);
            _copierFichier?.Invoke(chemin);
            return Preparer(d, GabaritMessage.Remplir(_modeleRecu, valeurs), "La conversation est ouverte : collez la facture avec Ctrl+V puis envoyez.");
        }
        catch (Exception ex) { Journal.Erreur("Préparation de la facture WhatsApp impossible", ex); return new(false, "Echec", "Impossible de préparer la facture pour WhatsApp."); }
    }
    private ResultatEnvoi Preparer(DestinataireWhatsApp d, string texte, string messagePrepare)
    {
        var tel = TelephoneHelper.Normaliser(d.Telephone);
        if (!tel.Valide || string.IsNullOrWhiteSpace(tel.Valeur)) return new(false, "Echec", "Téléphone invalide.");
        var numero = string.Concat(tel.Valeur.Where(char.IsDigit));
        var uri = new Uri($"https://wa.me/{numero}?text={Uri.EscapeDataString(texte)}");
        try { _ouvrir(uri); return new(true, "Prepare", messagePrepare); }
        catch (Exception ex) { Journal.Erreur("Ouverture du lien WhatsApp impossible", ex); return new(false, "Echec", "Impossible d'ouvrir WhatsApp."); }
    }
    private static void CopierFichier(string chemin)
    {
        var action = () => { var liste = new System.Collections.Specialized.StringCollection(); liste.Add(chemin); Clipboard.SetFileDropList(liste); };
        if (Application.Current?.Dispatcher.CheckAccess() == true) action();
        else if (Application.Current is { } app) app.Dispatcher.Invoke(action);
        else throw new InvalidOperationException("Le presse-papiers Windows n'est pas disponible.");
    }
}
