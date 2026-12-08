namespace Laundrypress.App.Models;

public enum ModeWhatsApp { Lien, Api }

/// <summary>Configuration locale à un poste. Son rendu texte ne révèle jamais le jeton.</summary>
public sealed record ConfigurationWhatsApp
{
    public IReadOnlyDictionary<string,string> Valider()
    {
        var erreurs=new Dictionary<string,string>(StringComparer.Ordinal);
        if(!Enum.IsDefined(Mode)) erreurs[nameof(Mode)]="Choisissez un mode valide.";
        if(Mode==ModeWhatsApp.Api)
        {
            if(string.IsNullOrWhiteSpace(IdNumero)||!IdNumero.All(char.IsAsciiDigit)) erreurs[nameof(IdNumero)]="L'identifiant du numéro doit contenir uniquement des chiffres.";
            if(string.IsNullOrWhiteSpace(Jeton)) erreurs[nameof(Jeton)]="Le jeton d'accès est obligatoire en mode API.";
            if(!System.Text.RegularExpressions.Regex.IsMatch(VersionApi??string.Empty,@"^v\d+\.\d+$")) erreurs[nameof(VersionApi)]="Format attendu : v27.0.";
            if(!System.Text.RegularExpressions.Regex.IsMatch(Langue??string.Empty,@"^[a-z]{2}_[A-Z]{2}$")) erreurs[nameof(Langue)]="Format attendu : fr_FR.";
            if(!System.Text.RegularExpressions.Regex.IsMatch(ModeleRecu??string.Empty,@"^[a-zA-Z0-9_]+$")) erreurs[nameof(ModeleRecu)]="Utilisez le nom technique du modèle approuvé.";
            if(!System.Text.RegularExpressions.Regex.IsMatch(ModeleRappel??string.Empty,@"^[a-zA-Z0-9_]+$")) erreurs[nameof(ModeleRappel)]="Utilisez le nom technique du modèle approuvé.";
            if(!System.Text.RegularExpressions.Regex.IsMatch(ModelePret??string.Empty,@"^[a-zA-Z0-9_]+$")) erreurs[nameof(ModelePret)]="Utilisez le nom technique du modèle approuvé.";
        }
        return erreurs;
    }
    public ModeWhatsApp Mode { get; init; } = ModeWhatsApp.Lien;
    public string IdNumero { get; init; } = string.Empty;
    public string Jeton { get; init; } = string.Empty;
    public string VersionApi { get; init; } = "v27.0";
    public string ModeleRecu { get; init; } = "facture_laundrypress";
    public string ModeleRappel { get; init; } = "rappel_laundrypress";
    public string ModelePret { get; init; } = "commande_pret_laundrypress";
    public string Langue { get; init; } = "fr";
    public override string ToString() => $"ConfigurationWhatsApp {{ Mode = {Mode}, IdNumero = {IdNumero}, Jeton = [masqué], VersionApi = {VersionApi}, ModeleRecu = {ModeleRecu}, ModeleRappel = {ModeleRappel}, ModelePret = {ModelePret}, Langue = {Langue} }}";
    public ConfigurationWhatsApp Masquer() => this with { Jeton = string.IsNullOrEmpty(Jeton) ? string.Empty : "••••••••" };
}
