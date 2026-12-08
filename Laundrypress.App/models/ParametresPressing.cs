using System.Text.RegularExpressions;

namespace Laundrypress.App.Models;

/// <summary>
/// Paramètres métier du pressing, avec des valeurs par défaut conformes
/// au cahier des charges (section 4.8). Objet mutable pour faciliter
/// la liaison WPF bidirectionnelle dans l'écran Paramètres.
/// </summary>
public partial class ParametresPressing
{
    public string NomPressing { get; set; } = "Laundrypress";
    public string Adresse { get; set; } = "Yaoundé, Cameroun";
    public string Telephone { get; set; } = "+237 600 000 000";
    public string Devise { get; set; } = "FCFA";
    public int DelaiStandardJours { get; set; } = 3;
    public int DelaiUrgenceJours { get; set; } = 1;
    public int SupplementUrgencePourcent { get; set; } = 30;
    public int SeuilPointsRemise { get; set; } = 50;
    public int RemiseFidelitePourcent { get; set; } = 10;
    public int JoursAbandon { get; set; } = 30;
    public string Email { get; set; } = string.Empty;
    public string Niu { get; set; } = string.Empty;
    public string Rccm { get; set; } = string.Empty;
    public string MentionLegale { get; set; } = string.Empty;
    public string UrlFacture { get; set; } = string.Empty;
    public int RappelApresJours { get; set; } = 2;
    public int RappelIntervalleJours { get; set; } = 3;
    public int RappelMax { get; set; } = 3;
    public string ModeleMessageRecu { get; set; } = "Bonjour {client}, voici votre facture {ticket}. Prévue le {date_prevue}. {pressing}";
    public string ModeleMessageRappel { get; set; } = "Bonjour {client}, votre linge (ticket {ticket}) est prêt depuis {jours} jours. {pressing}, {adresse}, {telephone}";
    public string ModeleMessagePret { get; set; } = "Bonjour {client}, votre commande {ticket} est prête à être retirée. {pressing}";

    /// <summary>
    /// Valide l'ensemble des propriétés. Renvoie un dictionnaire vide
    /// si tout est correct, sinon nom de propriété => message d'erreur.
    /// Fonction pure : aucun effet de bord, entièrement testable.
    /// </summary>
    public Dictionary<string, string> Valider()
    {
        var erreurs = new Dictionary<string, string>();

        // --- Champs textuels obligatoires ---
        if (string.IsNullOrWhiteSpace(NomPressing))
            erreurs[nameof(NomPressing)] = "Le nom du pressing est obligatoire.";
        else if (NomPressing.Trim().Length > 60)
            erreurs[nameof(NomPressing)] = "Le nom ne peut pas dépasser 60 caractères.";

        if (string.IsNullOrWhiteSpace(Adresse))
            erreurs[nameof(Adresse)] = "L'adresse est obligatoire.";

        if (string.IsNullOrWhiteSpace(Telephone))
            erreurs[nameof(Telephone)] = "Le téléphone est obligatoire.";
        else if (!RegexTelephone().IsMatch(Telephone.Trim()))
            erreurs[nameof(Telephone)] = "Le téléphone ne peut contenir que des chiffres, espaces, +, - et parenthèses.";

        if (string.IsNullOrWhiteSpace(Devise))
            erreurs[nameof(Devise)] = "La devise est obligatoire.";

        if (!string.IsNullOrWhiteSpace(Email) && !System.Net.Mail.MailAddress.TryCreate(Email.Trim(), out _))
            erreurs[nameof(Email)] = "L'adresse e-mail n'est pas valide.";
        if (Niu.Length > 30) erreurs[nameof(Niu)] = "Le NIU ne peut pas dépasser 30 caractères.";
        if (Rccm.Length > 30) erreurs[nameof(Rccm)] = "Le RCCM ne peut pas dépasser 30 caractères.";
        if (MentionLegale.Length > 200) erreurs[nameof(MentionLegale)] = "La mention légale ne peut pas dépasser 200 caractères.";
        if (UrlFacture.Length > 200 || (!string.IsNullOrWhiteSpace(UrlFacture)
            && (!Uri.TryCreate(UrlFacture.Trim(), UriKind.Absolute, out var url) || url.Scheme is not ("http" or "https"))))
            erreurs[nameof(UrlFacture)] = "L'adresse des factures doit être une URL HTTP ou HTTPS de 200 caractères maximum.";

        if (RappelApresJours is < 1 or > 60) erreurs[nameof(RappelApresJours)] = "Le délai avant le premier rappel doit être compris entre 1 et 60 jours.";
        if (RappelIntervalleJours is < 1 or > 30) erreurs[nameof(RappelIntervalleJours)] = "L'intervalle entre les rappels doit être compris entre 1 et 30 jours.";
        if (RappelMax is < 1 or > 10) erreurs[nameof(RappelMax)] = "Le nombre maximal de rappels doit être compris entre 1 et 10.";
        ValiderModele(ModeleMessageRecu, nameof(ModeleMessageRecu), erreurs);
        ValiderModele(ModeleMessageRappel, nameof(ModeleMessageRappel), erreurs);
        ValiderModele(ModeleMessagePret, nameof(ModeleMessagePret), erreurs);

        // --- Champs numériques ---
        if (DelaiStandardJours < 1 || DelaiStandardJours > 60)
            erreurs[nameof(DelaiStandardJours)] = "Le délai standard doit être compris entre 1 et 60 jours.";

        if (DelaiUrgenceJours < 1 || DelaiUrgenceJours > 60)
            erreurs[nameof(DelaiUrgenceJours)] = "Le délai d'urgence doit être compris entre 1 et 60 jours.";
        else if (DelaiUrgenceJours > DelaiStandardJours)
            erreurs[nameof(DelaiUrgenceJours)] = "Le délai d'urgence ne peut pas dépasser le délai standard.";

        if (SupplementUrgencePourcent < 0 || SupplementUrgencePourcent > 100)
            erreurs[nameof(SupplementUrgencePourcent)] = "Le supplément d'urgence doit être compris entre 0 et 100 %.";

        if (SeuilPointsRemise < 1 || SeuilPointsRemise > 100000)
            erreurs[nameof(SeuilPointsRemise)] = "Le seuil de points doit être compris entre 1 et 100 000.";

        if (RemiseFidelitePourcent < 1 || RemiseFidelitePourcent > 100)
            erreurs[nameof(RemiseFidelitePourcent)] = "La remise de fidélité doit être comprise entre 1 et 100 %.";

        if (JoursAbandon < 1 || JoursAbandon > 365)
            erreurs[nameof(JoursAbandon)] = "Le nombre de jours avant abandon doit être compris entre 1 et 365.";

        return erreurs;
    }

    /// <summary>
    /// Crée une copie indépendante pour pouvoir annuler les modifications.
    /// </summary>
    public ParametresPressing Copier() => new()
    {
        NomPressing = NomPressing,
        Adresse = Adresse,
        Telephone = Telephone,
        Devise = Devise,
        DelaiStandardJours = DelaiStandardJours,
        DelaiUrgenceJours = DelaiUrgenceJours,
        SupplementUrgencePourcent = SupplementUrgencePourcent,
        SeuilPointsRemise = SeuilPointsRemise,
        RemiseFidelitePourcent = RemiseFidelitePourcent,
        JoursAbandon = JoursAbandon,
        Email = Email, Niu = Niu, Rccm = Rccm, MentionLegale = MentionLegale, UrlFacture = UrlFacture,
        RappelApresJours = RappelApresJours, RappelIntervalleJours = RappelIntervalleJours, RappelMax = RappelMax,
        ModeleMessageRecu = ModeleMessageRecu, ModeleMessageRappel = ModeleMessageRappel, ModeleMessagePret = ModeleMessagePret
    };

    private static void ValiderModele(string? modele, string propriete, Dictionary<string, string> erreurs)
    {
        if (modele is null || modele.Length > 500)
        {
            erreurs[propriete] = "Le message est obligatoire et ne peut pas dépasser 500 caractères.";
            return;
        }
        var autorises = new HashSet<string>(["client", "ticket", "date_prevue", "jours", "pressing", "adresse", "telephone"], StringComparer.Ordinal);
        foreach (Match marqueur in Regex.Matches(modele, @"\{([^{}]*)\}"))
            if (!autorises.Contains(marqueur.Groups[1].Value))
            {
                erreurs[propriete] = $"Le marqueur {{{marqueur.Groups[1].Value}}} n'est pas autorisé.";
                return;
            }
        var sansMarqueursValides = Regex.Replace(modele, @"\{[^{}]*\}", string.Empty);
        if (Regex.IsMatch(sansMarqueursValides, @"[{}]")) erreurs[propriete] = "Un marqueur de message est mal formé.";
    }

    /// <summary>
    /// Regex pour valider un numéro de téléphone : uniquement chiffres ASCII, espaces,
    /// signes + et - et parenthèses. Compilée pour de meilleures performances.
    /// </summary>
    [GeneratedRegex(@"^[0-9\s\+\-\(\)]+$")]
    private static partial Regex RegexTelephone();
}
