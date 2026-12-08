namespace Laundrypress.App.Models;

public class PaiementDetail : Paiement
{
    public string NumeroTicket { get; set; } = string.Empty;
    public string ClientNom { get; set; } = string.Empty;
    public string UtilisateurNom { get; set; } = string.Empty;
}
