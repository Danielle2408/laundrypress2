namespace Laundrypress.App.Helpers;

/// <summary>Déclare les couples texte/fond dont le contraste est contrôlé à la livraison.</summary>
public sealed record CoupleContraste(string CleTexte, string CleFond, string Usage, double RatioMinimum = 4.5);

public static class PaletteAccessibilite
{
    public static IReadOnlyList<CoupleContraste> Couples { get; } =
    [
        // Texte courant, indication et états de saisie.
        new("CouleurTexte", "CouleurCarte", "Texte principal"),
        new("CouleurTexte", "CouleurFondApp", "Texte principal sur fond d'application"),
        new("CouleurTexteSecondaire", "CouleurCarte", "Texte secondaire sur carte"),
        new("CouleurTexteSecondaire", "CouleurFondApp", "Texte secondaire"),
        new("CouleurTexteDiscretAccessible", "CouleurCarte", "Indication et placeholder"),
        new("CouleurTexteDiscretAccessible", "CouleurFondApp", "Placeholder sur fond d'application"),
        new("CouleurTexteSurPrimaire", "CouleurPrimaire", "Bouton principal orange"),
        new("CouleurTexteSurPrimaire", "CouleurPrimaireSurvol", "Bouton orange survolé"),
        new("CouleurTexteSurPrimaire", "CouleurPrimaireFonce", "Bouton orange pressé"),
        new("CouleurTexte", "CouleurPrimaireClair", "Texte de bouton désactivé"),
        new("CouleurTexte", "CouleurPrimaireDesactive", "Texte désactivé"),
        new("CouleurAccentSurvol", "CouleurCarte", "Orange foncé sur blanc"),
        new("CouleurAccentSurvol", "CouleurFondApp", "Orange foncé sur fond gris"),
        new("CouleurTexteMenuAccessible", "CouleurMenuFond", "Texte du menu"),
        new("CouleurTexteMenuAccessible", "CouleurMenuSurvolSolide", "Texte du menu survolé et actif"),
        new("CouleurTexteSurAnthracite", "CouleurAnthraciteProfond", "Texte du panneau de connexion"),
        new("CouleurTexteSurAnthracite", "CouleurMenuFond", "Texte du menu latéral"),
        new("CouleurTexte", "CouleurCarte", "Texte sur carte blanche"),
        new("CouleurTexte", "CouleurFondSurvol", "Texte de ligne survolée"),
        new("CouleurTexte", "CouleurPrimaireClair", "Texte de ligne sélectionnée"),
        new("CouleurTexteSurPrimaire", "CouleurPrimaire", "Bouton primaire"),
        new("CouleurTexteSurDanger", "CouleurDangerBouton", "Bouton danger"),
        new("CouleurTexteSurDanger", "CouleurDangerBoutonSurvol", "Bouton danger survolé"),
        new("CouleurTexteSurDanger", "CouleurDangerBoutonPresse", "Bouton danger pressé"),
        new("CouleurTexteDangerAccessible", "CouleurDangerDesactive", "Bouton danger désactivé"),
        new("CouleurTexteAccentAccessible", "CouleurAccent", "Texte sur orange"),
        new("CouleurStatutRecuTexte", "CouleurStatutRecuFond", "Badge reçu"),
        new("CouleurStatutEnTraitementTexte", "CouleurStatutEnTraitementFond", "Badge en traitement"),
        new("CouleurStatutEnTraitementIndicateur", "CouleurStatutEnTraitementFond", "Indicateur en traitement", 3),
        new("CouleurStatutPretTexte", "CouleurStatutPretFond", "Badge prêt"),
        new("CouleurStatutRetireTexte", "CouleurStatutRetireFond", "Badge retiré"),
        new("CouleurStatutAnnuleTexte", "CouleurStatutAnnuleFond", "Badge annulé et retard"),
        new("CouleurTexteDangerAccessible", "CouleurTypeIncidentPerteFond", "Badge incident perte"),
        new("CouleurTexteAccentAccessible", "CouleurTypeIncidentDommageFond", "Badge incident dommage"),
        new("CouleurTexteSecondaire", "CouleurTypeIncidentAutreFond", "Badge incident autre"),
        new("CouleurTexteSuccesAccessible", "CouleurSuccesClair", "Toast succès et badge actif"),
        new("CouleurTexteDangerAccessible", "CouleurDangerClair", "Toast erreur et badge inactif"),
        new("CouleurTexteInfoAccessible", "CouleurInfoClair", "Toast d'information"),
        new("CouleurTexte", "CouleurCarte", "Corps des toasts"),
        // Les éléments graphiques d'icône ont une taille inférieure à 24 px : seuil WCAG 3:1.
        new("CouleurSucces", "CouleurSuccesClair", "Icône de succès", 3),
        new("CouleurDanger", "CouleurDangerClair", "Icône d'erreur", 3),
        new("CouleurInfo", "CouleurInfoClair", "Icône d'information", 3),
        new("CouleurPrimaire", "CouleurMenuFond", "Chemise orange sur menu sombre", 3),
        new("CouleurPrimaire", "CouleurAnthraciteProfond", "Chemise orange sur panneau sombre", 3),
        new("CouleurTexte", "CouleurPrimaire", "Lettres LP anthracite sur chemise orange", 4.5)
    ];
}
