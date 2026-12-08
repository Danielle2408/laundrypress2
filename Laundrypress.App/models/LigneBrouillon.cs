using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Laundrypress.App.Models;

/// <summary>Article éditable du dépôt, indépendant des contrôles WPF.</summary>
public sealed class LigneBrouillon : INotifyPropertyChanged
{
    private decimal _prixUnitaire;
    public event PropertyChangedEventHandler? PropertyChanged;
    public int TypeVetementId { get; set; }
    public string TypeVetementNom { get; set; } = string.Empty;
    public string? LibellePersonnalise { get; set; }
    public int ServiceId { get; set; }
    public string ServiceNom { get; set; } = string.Empty;
    public int Quantite { get; set; } = 1;
    public decimal PrixUnitaire
    {
        get => _prixUnitaire;
        set
        {
            if (_prixUnitaire == value) return;
            _prixUnitaire = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(SousTotal));
        }
    }
    public string? Couleur { get; set; }
    public string? Remarque { get; set; }
    public byte[]? Photo { get; set; }
    public decimal SousTotal => Quantite * PrixUnitaire;
    public string Libelle => $"{Quantite} × {TypeVetementNom} — {ServiceNom}";
    public string Details => string.Join(" · ", new[] { Couleur?.Trim(), Remarque?.Trim() }.Where(s => !string.IsNullOrWhiteSpace(s)));
    private void OnPropertyChanged([CallerMemberName] string? nom = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
}
