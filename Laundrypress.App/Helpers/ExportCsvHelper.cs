using System.Globalization;
using System.IO;
using System.Text;
using Laundrypress.App.Models;

namespace Laundrypress.App.Helpers;

public static class ExportCsvHelper
{
    private const string Entetes = "Date;Heure;Ticket;Client;Mode;Montant;Caissier";
    private const string EntetesImpayes = "Ticket;Client;Téléphone;Statut;Date prévue;Total;Déjà payé;Reste à payer";

    public static string Construire(IEnumerable<PaiementDetail> paiements, string devise)
    {
        ArgumentNullException.ThrowIfNull(paiements);
        var lignes = new List<string> { Entetes };
        foreach (var paiement in paiements.OrderBy(p => p.DatePaiement).ThenBy(p => p.Id))
        {
            var champs = new[]
            {
                paiement.DatePaiement.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                paiement.DatePaiement.ToString("HH:mm", CultureInfo.InvariantCulture),
                paiement.NumeroTicket,
                paiement.ClientNom,
                paiement.Mode.Libelle(),
                paiement.Montant.ToString("0", CultureInfo.InvariantCulture),
                paiement.UtilisateurNom
            };
            lignes.Add(string.Join(';', champs.Select(Echapper)));
        }
        return string.Join("\r\n", lignes);
    }

    public static string ConstruireImpayes(IEnumerable<CommandeListeItem> commandes, string devise)
    {
        ArgumentNullException.ThrowIfNull(commandes);
        var lignes = new List<string> { EntetesImpayes };
        foreach (var commande in commandes.OrderBy(c => c.DatePrevue).ThenBy(c => c.Id))
        {
            var champs = new[]
            {
                commande.NumeroTicket,
                commande.ClientNom,
                commande.ClientTelephone,
                commande.Statut.Libelle(),
                commande.DatePrevue.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                commande.MontantTotal.ToString("0", CultureInfo.InvariantCulture),
                commande.MontantPaye.ToString("0", CultureInfo.InvariantCulture),
                commande.ResteAPayer.ToString("0", CultureInfo.InvariantCulture)
            };
            lignes.Add(string.Join(';', champs.Select(Echapper)));
        }
        return string.Join("\r\n", lignes);
    }

    public static void Ecrire(string chemin, string contenu)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(chemin);
        ArgumentNullException.ThrowIfNull(contenu);
        File.WriteAllText(chemin, contenu, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    private static string Echapper(string valeur)
    {
        if (!valeur.Contains(';') && !valeur.Contains('"') && !valeur.Contains('\r') && !valeur.Contains('\n')) return valeur;
        return $"\"{valeur.Replace("\"", "\"\"")}\"";
    }
}
