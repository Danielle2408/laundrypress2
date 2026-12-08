using Laundrypress.App.Helpers;

namespace Laundrypress.App.Models;

/// <summary>Commande prête depuis assez longtemps pour être considérée abandonnée.</summary>
public sealed class CommandeAbandonnee : CommandeListeItem
{
    public DateTime DatePret { get; set; }
    public int JoursDepuisPret => RegleAbandon.JoursEcoules(DatePret, DateTime.Now);
}
