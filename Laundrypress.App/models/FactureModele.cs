namespace Laundrypress.App.Models;

public sealed record FactureLigneModele(string Designation, string? Detail, int Quantite, string PrixUnitaire, string Montant);
public sealed record FacturePaiementModele(string Date, string Mode, string Montant);

/// <summary>Projection pure et indépendante de WPF pour l'impression ou l'export facture.</summary>
public sealed record FactureModele
{
    public string NomPressing { get; init; } = string.Empty;
    public string Adresse { get; init; } = string.Empty;
    public string Telephone { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Niu { get; init; } = string.Empty;
    public string Rccm { get; init; } = string.Empty;
    public string MentionLegale { get; init; } = string.Empty;
    public string NumeroFacture { get; init; } = string.Empty;
    public string DateEmission { get; init; } = string.Empty;
    public string DateDepot { get; init; } = string.Empty;
    public string DatePrevue { get; init; } = string.Empty;
    public string ClientNom { get; init; } = string.Empty;
    public string ClientTelephone { get; init; } = string.Empty;
    public IReadOnlyList<FactureLigneModele> Lignes { get; init; } = [];
    public string? SousTotal { get; init; }
    public bool Urgente { get; init; }
    public string? Remise { get; init; }
    public string Total { get; init; } = string.Empty;
    public string DejaPaye { get; init; } = string.Empty;
    public string ResteAPayer { get; init; } = string.Empty;
    public string StatutPaiement { get; init; } = string.Empty;
    public IReadOnlyList<FacturePaiementModele> Paiements { get; init; } = [];
    public string Conditions { get; init; } = string.Empty;
    public string ChargeQr { get; init; } = string.Empty;
}
