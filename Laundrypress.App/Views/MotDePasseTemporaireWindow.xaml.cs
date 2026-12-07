using System.Windows;
using Laundrypress.App.Services;

namespace Laundrypress.App.Views;

/// <summary>Affiche une seule fois un mot de passe de démarrage, effacé à la fermeture.</summary>
public partial class MotDePasseTemporaireWindow : Window
{
    private string? _motDePasse;
    public MotDePasseTemporaireWindow(string motDePasse)
    {
        InitializeComponent();
        _motDePasse=motDePasse;
        Valeur.Text=motDePasse;
        Closed+=(_,_)=>{ _motDePasse=null; Valeur.Text=string.Empty; };
    }
    private void Copier_Click(object sender,RoutedEventArgs e)
    {
        if(string.IsNullOrEmpty(_motDePasse))return;
        Clipboard.SetText(_motDePasse);
        NotificationService.Succes("Copié");
    }
    private void Fermer_Click(object sender,RoutedEventArgs e)=>Close();
}
