namespace Laundrypress.App.Models;

public enum ResultatChangementAdmin // Résultat d'une modification de compte soumise à la protection du dernier administrateur.
{
    Ok,           // La modification a été enregistrée.
    DernierAdmin, // La modification laisserait l'application sans administrateur actif.
    NonTrouve     // Le compte ciblé est introuvable.
}