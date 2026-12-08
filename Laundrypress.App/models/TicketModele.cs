namespace Laundrypress.App.Models;

public sealed record LigneTicketModele(string Libelle, string? Detail, string MontantTexte);

/// <summary>Données sans dépendance WPF utilisées pour composer et imprimer un ticket.</summary>
public sealed class TicketModele
{
    public string NomPressing { get; init; } = string.Empty;
    public string Adresse { get; init; } = string.Empty;
    public string Telephone { get; init; } = string.Empty;
    public string NumeroTicket { get; init; } = string.Empty;
    public string DateDepotTexte { get; init; } = string.Empty;
    public string ClientNom { get; init; } = string.Empty;
    public string ClientTelephone { get; init; } = string.Empty;
    public List<LigneTicketModele> Lignes { get; init; } = [];
    public string? SousTotalTexte { get; init; }
    public bool Urgent { get; init; }
    public decimal RemisePourcent { get; init; }
    public string TexteRemise { get; init; } = string.Empty;
    public string TotalTexte { get; init; } = string.Empty;
    public string PayeTexte { get; init; } = string.Empty;
    public string ResteTexte { get; init; } = string.Empty;
    public string DatePrevueTexte { get; init; } = string.Empty;
    public string? Remarque { get; init; }
    public string MessageBas { get; init; } = "Merci de votre confiance";
}
