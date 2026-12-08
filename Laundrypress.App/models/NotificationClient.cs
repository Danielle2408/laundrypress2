using System.ComponentModel;

namespace Laundrypress.App.Models;

public sealed class NotificationClient
{
    public int Id { get; set; }
    public int CommandeId { get; set; }
    public int ClientId { get; set; }
    public string Type { get; set; } = "Rappel";
    public string Canal { get; set; } = "Lien";
    public string Statut { get; set; } = "Prepare";
    public string? Detail { get; set; }
    public DateTime DateEnvoi { get; set; }
    public int? UtilisateurId { get; set; }
}

public sealed class CandidatRappel : INotifyPropertyChanged
{
    private bool _selectionne;
    public event PropertyChangedEventHandler? PropertyChanged;
    public int CommandeId { get; set; }
    public int ClientId { get; set; }
    public string Ticket { get; set; } = string.Empty;
    public string NomClient { get; set; } = string.Empty;
    public string GroupeClient => NomClient;
    public string Telephone { get; set; } = string.Empty;
    public bool AccepteWhatsApp { get; set; }
    public DateTime DatePret { get; set; }
    public int JoursDepuisPret => Math.Max(0,(DateTime.Today-DatePret.Date).Days);
    public int NombreRappels { get; set; }
    public DateTime? DernierRappel { get; set; }
    public decimal ResteAPayer { get; set; }
    public bool Selectionne { get=>_selectionne; set { if(_selectionne==value)return;_selectionne=value;PropertyChanged?.Invoke(this,new PropertyChangedEventArgs(nameof(Selectionne))); } }
    public bool Eligible { get; set; }
    public bool EnRetard { get; set; }
    public string Raison { get; set; } = string.Empty;
}

public sealed record DestinataireWhatsApp(string Telephone, string Nom);
public sealed record ResultatEnvoi(bool Succes, string Statut, string Message);
