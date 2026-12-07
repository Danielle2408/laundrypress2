using System.Windows;
using System.Windows.Controls;
using Laundrypress.App.Models;
using Laundrypress.App.Services;
using Laundrypress.App.Helpers;

namespace Laundrypress.App.Views;

/// <summary>
/// Vue provisoire de gestion des utilisateurs.
/// </summary>
public partial class UtilisateursView : UserControl
{
    private readonly List<UtilisateurListeItem> _items = [];
    private UtilisateurListeItem? _selection;
    public UtilisateursView()
    {
        InitializeComponent();
        Role.ItemsSource = Enum.GetValues<RoleUtilisateur>();
        Role.SelectedItem = RoleUtilisateur.Operateur;
        _ = ActualiserAsync();
        Loaded += (_, _) => Animations.FadeIn(ConteneurPrincipal);
    }

    private async Task ActualiserAsync()
    {
        try { var resultat=await App.Utilisateurs.ObtenirTousAsync(); if(!resultat.Succes){Erreur.Text=resultat.Message;return;} _items.Clear(); _items.AddRange(resultat.Valeur??Array.Empty<UtilisateurListeItem>()); Filtrer(); }
        catch (Exception ex) { Journal.Erreur("Chargement des utilisateurs impossible", ex); Erreur.Text="Impossible de charger les comptes. Vérifiez la connexion à la base."; }
    }
    private void Filtrer()
    {
        // Le ComboBox peut lever SelectionChanged pendant InitializeComponent,
        // avant la création de la grille et des champs de recherche.
        if (Recherche is null || FiltreActif is null || Grille is null) return;
        var texte=Recherche.Text.Trim(); var etat=FiltreActif.SelectedIndex;
        Grille.ItemsSource=_items.Where(x=>(etat==0 || x.Actif==(etat==1)) && (texte.Length==0 || x.Nom.Contains(texte,StringComparison.OrdinalIgnoreCase) || x.Login.Contains(texte,StringComparison.OrdinalIgnoreCase))).ToList();
    }
    private void Recherche_TextChanged(object sender,TextChangedEventArgs e)=>Filtrer();
    private async void Actualiser_Click(object sender,RoutedEventArgs e)=>await ActualiserAsync();
    private void Filtre_Changed(object sender,SelectionChangedEventArgs e)=>Filtrer();
    private void Grille_SelectionChanged(object sender,SelectionChangedEventArgs e)
    {
        _selection=Grille.SelectedItem as UtilisateurListeItem;
        if(_selection is null)return;
        TitreFormulaire.Text="Modifier le compte"; Nom.Text=_selection.Nom; Login.Text=_selection.Login; Role.SelectedItem=_selection.Role;
        MotDePasse.Clear(); MotDePasse.Visibility=Visibility.Collapsed; LibelleMotDePasse.Visibility=Visibility.Collapsed;
        EtatBouton.Visibility=Visibility.Visible; EtatBouton.Content=_selection.Actif?"Désactiver":"Réactiver"; ResetBouton.Visibility=Visibility.Visible; Erreur.Text="";
    }
    private void Nouveau_Click(object sender,RoutedEventArgs e)
    {
        Grille.SelectedItem=null; _selection=null; TitreFormulaire.Text="Nouvel utilisateur"; Nom.Clear(); Login.Clear(); Role.SelectedItem=RoleUtilisateur.Operateur;
        MotDePasse.Visibility=Visibility.Visible; LibelleMotDePasse.Visibility=Visibility.Visible; MotDePasse.Clear(); EtatBouton.Visibility=Visibility.Collapsed; ResetBouton.Visibility=Visibility.Collapsed; Erreur.Text="";
    }
    private void Generer_Click(object sender,RoutedEventArgs e)=>MotDePasse.Password=GenerateurMotDePasse.Generer();
    private void Copier_Click(object sender,RoutedEventArgs e) { if(!string.IsNullOrEmpty(MotDePasse.Password)) Clipboard.SetText(MotDePasse.Password); }
    private async void Enregistrer_Click(object sender,RoutedEventArgs e)
    {
        try
        {
            ResultatUtilisateurs<UtilisateurListeItem> r;
            if(_selection is null) r=await App.Utilisateurs.CreerAsync(Nom.Text,Login.Text,(RoleUtilisateur)Role.SelectedItem!,MotDePasse.Password);
            else r=await App.Utilisateurs.ModifierAsync(_selection.Id,Nom.Text,Login.Text,(RoleUtilisateur)Role.SelectedItem!);
            if(!r.Succes){Erreur.Text=r.Message; return;}
            NotificationService.Succes(r.Message); await ActualiserAsync();
        }
        catch(Exception ex){Journal.Erreur("Enregistrement utilisateur impossible",ex); Erreur.Text="Enregistrement impossible. Vérifiez la base et le login.";}
    }
    private async void ChangerEtat_Click(object sender,RoutedEventArgs e)
    {
        if(_selection is null)return;
        var actif=!_selection.Actif;
        if(!MessageService.Confirmer(actif?"Réactiver ce compte ?":"Désactiver ce compte ?","Gestion des utilisateurs"))return;
        var r=await App.Utilisateurs.ChangerEtatAsync(_selection.Id,actif); if(!r.Succes){Erreur.Text=r.Message;return;} await ActualiserAsync();
    }
    private async void Reset_Click(object sender,RoutedEventArgs e)
    {
        if(_selection is null || !MessageService.Confirmer("Générer un mot de passe temporaire pour cet utilisateur ?","Réinitialiser le mot de passe"))return;
        var r=await Task.Run(()=>App.Utilisateurs.ReinitialiserMotDePasse(_selection.Id));
        if(!r.Succes || r.Valeur is null){Erreur.Text=r.Message;return;}
        var fenetre=new MotDePasseTemporaireWindow(r.Valeur);
        if(Window.GetWindow(this) is { } parent)fenetre.Owner=parent;
        fenetre.ShowDialog();
    }
}
