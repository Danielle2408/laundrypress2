using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using Laundrypress.App.Data;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Views;

namespace Laundrypress.App.Services;

public sealed class RecuService
{
    private readonly IPaiementRepository _depot;
    private readonly IParametresService _parametres;
    private readonly Func<int, Task<ResultatOperation<DetailCommande?>>> _chargerCommande;
    private readonly Func<bool> _autorise;
    public RecuService(IPaiementRepository depot, IParametresService parametres,
        Func<int, Task<ResultatOperation<DetailCommande?>>>? chargerCommande = null, Func<bool>? autorise = null)
    {
        _depot = depot ?? throw new ArgumentNullException(nameof(depot));
        _parametres = parametres ?? throw new ArgumentNullException(nameof(parametres));
        _chargerCommande = chargerCommande ?? (id => App.Commandes.ObtenirDetailAsync(id));
        _autorise = autorise ?? (() => App.Auth.PeutVoirRecette());
    }

    public static RecuModele ConstruireModele(PaiementDetail paiement, IReadOnlyList<Paiement> tousLesPaiementsDeLaCommande,
        decimal totalCommande, ParametresPressing parametres)
    {
        var tries = tousLesPaiementsDeLaCommande.OrderBy(p => p.DatePaiement).ThenBy(p => p.Id).ToArray();
        var cumuls = PaiementCalculs.CalculerCumuls(tries);
        var index = Array.FindIndex(tries, p => p.Id == paiement.Id);
        if (index < 0) index = Array.FindIndex(tries, p => ReferenceEquals(p, paiement));
        var dejaPaye = index >= 0 ? cumuls[index] : tries.Where(p => p.DatePaiement < paiement.DatePaiement || (p.DatePaiement == paiement.DatePaiement && p.Id <= paiement.Id)).Sum(p => p.Montant);
        var devise = parametres.Devise;
        return new RecuModele
        {
            NomPressing = parametres.NomPressing, Adresse = parametres.Adresse, Telephone = parametres.Telephone,
            NumeroRecu = $"RC-{paiement.Id:D6}", DateTexte = FormatDate.Complet(paiement.DatePaiement),
            NumeroTicket = paiement.NumeroTicket, ClientNom = paiement.ClientNom, ModeLibelle = paiement.Mode.Libelle(),
            MontantPayeTexte = MonnaieHelper.Formater(paiement.Montant, devise),
            TotalCommandeTexte = MonnaieHelper.Formater(totalCommande, devise),
            DejaPayeApresTexte = MonnaieHelper.Formater(dejaPaye, devise),
            ResteApresTexte = MonnaieHelper.Formater(Math.Max(0m, totalCommande - dejaPaye), devise),
            CaissierNom = paiement.UtilisateurNom
        };
    }

    public static FlowDocument GenererFlowDocument(RecuModele modele)
    {
        var document = new FlowDocument { PageWidth = 302, PagePadding = new Thickness(12), ColumnWidth = 278,
            FontFamily = new FontFamily("Segoe UI"), FontSize = 12, Foreground = Brushes.Black, Background = Brushes.White };
        Ajouter(document, modele.NomPressing, true, 14, TextAlignment.Center);
        Ajouter(document, modele.Adresse, false, 9, TextAlignment.Center);
        Ajouter(document, modele.Telephone, false, 9, TextAlignment.Center);
        Separateur(document);
        Ajouter(document, modele.Titre, true, 12, TextAlignment.Center);
        Ajouter(document, modele.NumeroRecu, true, 11, TextAlignment.Center);
        Ajouter(document, $"Date : {modele.DateTexte}");
        Ajouter(document, $"Ticket : {modele.NumeroTicket}");
        Ajouter(document, $"Client : {modele.ClientNom}");
        Ajouter(document, $"Mode : {modele.ModeLibelle}");
        Separateur(document);
        Ajouter(document, modele.MontantPayeTexte, true, 20, TextAlignment.Center);
        Ajouter(document, "Montant payé", true, 10, TextAlignment.Center);
        Separateur(document);
        Ajouter(document, $"Total commande : {modele.TotalCommandeTexte}");
        Ajouter(document, $"Déjà payé : {modele.DejaPayeApresTexte}");
        Ajouter(document, $"Reste à payer : {modele.ResteApresTexte}", true);
        Ajouter(document, $"Caissier : {modele.CaissierNom}");
        Separateur(document);
        Ajouter(document, modele.MessageBas, true, 10, TextAlignment.Center);
        return document;
    }

    public async Task<ResultatOperation> ApercuAsync(int paiementId)
    {
        try
        {
            if (!_autorise()) return new(false, "Accès refusé");
            var paiement = await Task.Run(() => _depot.ObtenirParId(paiementId));
            if (paiement is null) return new(false, "Paiement introuvable");
            var tous = await Task.Run(() => _depot.ObtenirParCommande(paiement.CommandeId));
            var commande = await _chargerCommande(paiement.CommandeId);
            if (!commande.Succes || commande.Valeur is null) return new(false, commande.Message);
            var modele = ConstruireModele(paiement, tous, commande.Valeur.Commande.MontantTotal, _parametres.Courants);
            new TicketApercuWindow(() => GenererFlowDocument(modele), modele.NumeroRecu) { Owner = Application.Current.MainWindow }.ShowDialog();
            return new(true, string.Empty);
        }
        catch (Exception ex) { Journal.Erreur($"Impossible d'ouvrir le reçu #{paiementId}", ex); return new(false, "Impossible de charger le reçu. Vérifiez la connexion."); }
    }

    private static void Separateur(FlowDocument document) => Ajouter(document, "────────────────────────", false, 9, TextAlignment.Center);
    private static void Ajouter(FlowDocument document, string texte, bool gras = false, double taille = 10, TextAlignment alignement = TextAlignment.Left) =>
        document.Blocks.Add(new Paragraph(new Run(texte)) { Margin = new Thickness(0, 3, 0, 3), FontWeight = gras ? FontWeights.Bold : FontWeights.Normal, FontSize = taille, TextAlignment = alignement });
}
