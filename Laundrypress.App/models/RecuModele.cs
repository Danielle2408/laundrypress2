namespace Laundrypress.App.Models;

public class RecuModele
{
    public string NomPressing { get; set; } = string.Empty;
    public string Adresse { get; set; } = string.Empty;
    public string Telephone { get; set; } = string.Empty;
    public string Titre { get; set; } = "REÇU DE PAIEMENT";
    public string NumeroRecu { get; set; } = string.Empty;
    public string DateTexte { get; set; } = string.Empty;
    public string NumeroTicket { get; set; } = string.Empty;
    public string ClientNom { get; set; } = string.Empty;
    public string ModeLibelle { get; set; } = string.Empty;
    public string MontantPayeTexte { get; set; } = string.Empty;
    public string TotalCommandeTexte { get; set; } = string.Empty;
    public string DejaPayeApresTexte { get; set; } = string.Empty;
    public string ResteApresTexte { get; set; } = string.Empty;
    public string CaissierNom { get; set; } = string.Empty;
    public string MessageBas { get; set; } = "Merci de votre confiance";
}
