using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.ViewModels;

namespace Laundrypress.App.Views;

/// <summary>
/// Écran Tarifs et services (M5).
/// Le code-behind reste strictement limité aux mécanismes visuels :
/// génération dynamique des colonnes de la grille des prix, navigation clavier et animations.
/// </summary>
public partial class TarifsView : UserControl
{
    private readonly TarifsViewModel _viewModel;

    public TarifsView()
    {
        InitializeComponent();

        _viewModel = new TarifsViewModel();
        _viewModel.GrilleReconstruite += (_, _) => ConstruireColonnesGrille();
        _viewModel.ValidationEditionDemandee += (_, _) => ValiderEditionEnCours();
        _viewModel.AnnulationEditionDemandee += (_, _) => AnnulerEditionEnCours();
        _viewModel.FocusNomServiceDemande += (_, _) => ChampNomService.DonnerFocus();

        DataContext = _viewModel;

        Loaded += (_, _) =>
        {
            Animations.FadeIn(ConteneurPrincipal);
            Animations.SlideIn(ConteneurPrincipal, 16, 300);
        };

        Unloaded += (_, _) => _viewModel.Dispose();
    }

    /// <summary>
    /// Construit dynamiquement les colonnes de la grille des prix :
    /// colonne fixe "Vêtement" à gauche, puis une colonne éditable par service.
    /// </summary>
    private void ConstruireColonnesGrille()
    {
        GrilleTarifsDataGrid.FrozenColumnCount = 0;
        GrilleTarifsDataGrid.Columns.Clear();

        // Première colonne fixe : nom du type de vêtement
        var colonneVetement = new DataGridTemplateColumn
        {
            Header = "VÊTEMENT",
            IsReadOnly = true,
            MinWidth = 150,
            Width = new DataGridLength(180, DataGridLengthUnitType.Pixel),
            CellTemplate = CreerTemplateVetement()
        };
        GrilleTarifsDataGrid.Columns.Add(colonneVetement);

        var templateAffichage = FindResource("TemplateCelluleAffichage") as DataTemplate;
        var templateEdition = FindResource("TemplateCelluleEdition") as DataTemplate;

        foreach (var service in _viewModel.ServicesPourGrille)
        {
            var colonne = new DataGridTemplateColumn
            {
                Header = CreerEnteteColonneService(service),
                IsReadOnly = false,
                MinWidth = 120,
                Width = new DataGridLength(145, DataGridLengthUnitType.Pixel),
                CellTemplate = CreerTemplateCelluleService(service.Id, templateAffichage),
                CellEditingTemplate = CreerTemplateCelluleService(service.Id, templateEdition)
            };

            GrilleTarifsDataGrid.Columns.Add(colonne);
        }

        GrilleTarifsDataGrid.FrozenColumnCount = 1;
    }

    private DataTemplate CreerTemplateVetement()
    {
        var texte = new FrameworkElementFactory(typeof(TextBlock));
        texte.SetBinding(TextBlock.TextProperty, new Binding(nameof(LigneGrillePrixViewModel.NomTypeVetement)));
        texte.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
        texte.SetValue(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center);
        texte.SetValue(TextBlock.MarginProperty, new Thickness(16, 0, 16, 0));
        texte.SetValue(TextBlock.ForegroundProperty, TryFindResource("BrosseTexte") ?? Brushes.Black);

        return new DataTemplate { VisualTree = texte };
    }

    private UIElement CreerEnteteColonneService(Service service)
    {
        var panneau = new StackPanel
        {
            Orientation = Orientation.Vertical,
            HorizontalAlignment = HorizontalAlignment.Right
        };

        var nom = new TextBlock
        {
            Text = service.Nom,
            FontWeight = FontWeights.SemiBold,
            Foreground = service.Actif
                ? TryFindResource("BrosseTexteSecondaire") as Brush ?? Brushes.SlateGray
                : TryFindResource("BrosseTexteDiscret") as Brush ?? Brushes.Gray,
            HorizontalAlignment = HorizontalAlignment.Right,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        panneau.Children.Add(nom);

        if (!service.Actif)
        {
            panneau.Children.Add(new TextBlock
            {
                Text = "Désactivé",
                FontSize = 12,
                FontWeight = FontWeights.Normal,
                Foreground = TryFindResource("BrosseTexteDiscret") as Brush ?? Brushes.Gray,
                HorizontalAlignment = HorizontalAlignment.Right
            });
        }

        return panneau;
    }

    private static DataTemplate CreerTemplateCelluleService(int serviceId, DataTemplate? modeleContenu)
    {
        var contentControl = new FrameworkElementFactory(typeof(ContentControl));
        contentControl.SetValue(FocusableProperty, false);
        contentControl.SetBinding(
            ContentControl.ContentProperty,
            new Binding($"{nameof(LigneGrillePrixViewModel.Cellules)}[{serviceId}]"));

        if (modeleContenu is not null)
            contentControl.SetValue(ContentControl.ContentTemplateProperty, modeleContenu);

        return new DataTemplate { VisualTree = contentControl };
    }

    // ==================== INTERACTION CLAVIER & SOURIS DANS LA GRILLE ====================

    private void DataGridCell_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not DataGridCell cell || cell.IsReadOnly || cell.IsEditing)
            return;

        // Valide une éventuelle cellule ouverte ailleurs avant d'activer celle-ci
        ValiderEditionEnCours();

        // Édition au premier clic pour fluidifier la saisie de plusieurs tarifs
        e.Handled = true;
        if (!cell.IsFocused)
            cell.Focus();

        GrilleTarifsDataGrid.CurrentCell = new DataGridCellInfo(cell);
        GrilleTarifsDataGrid.BeginEdit();
    }

    private void CelluleEditionTextBox_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is not TextBox textBox)
            return;

        if (textBox.DataContext is CelluleGrilleViewModel cellule)
            cellule.DebuterEdition();

        textBox.Focus();
        textBox.SelectAll();
    }

    private void CelluleEditionTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;

            var cellInfo = GrilleTarifsDataGrid.CurrentCell;
            var indexLigne = GrilleTarifsDataGrid.Items.IndexOf(cellInfo.Item);
            var indexColonne = cellInfo.Column is not null
                ? GrilleTarifsDataGrid.Columns.IndexOf(cellInfo.Column)
                : -1;

            ValiderEditionEnCours();

            // Passe automatiquement à la cellule du dessous pour enchaîner les tarifs d'un service
            if (indexLigne >= 0 && indexLigne + 1 < GrilleTarifsDataGrid.Items.Count && indexColonne >= 1)
            {
                var ligneSuivante = GrilleTarifsDataGrid.Items[indexLigne + 1];
                var colonneCible = GrilleTarifsDataGrid.Columns[indexColonne];
                GrilleTarifsDataGrid.CurrentCell = new DataGridCellInfo(ligneSuivante, colonneCible);
                GrilleTarifsDataGrid.ScrollIntoView(ligneSuivante, colonneCible);
                GrilleTarifsDataGrid.BeginEdit();
            }
        }
        else if (e.Key == Key.Escape)
        {
            e.Handled = true;
            if (sender is TextBox tb && tb.DataContext is CelluleGrilleViewModel cellule)
                cellule.AnnulerEdition();

            AnnulerEditionEnCours();
        }
    }

    private void GrilleTarifsDataGrid_CellEditEnding(object? sender, DataGridCellEditEndingEventArgs e)
    {
        if (e.EditAction != DataGridEditAction.Commit)
            return;

        var cellule = TrouverCelluleDepuisElement(e.EditingElement);
        cellule?.TerminerEdition();
    }

    private void ValiderEditionEnCours()
    {
        GrilleTarifsDataGrid.CommitEdit(DataGridEditingUnit.Cell, true);
        GrilleTarifsDataGrid.CommitEdit(DataGridEditingUnit.Row, true);
    }

    private void AnnulerEditionEnCours()
    {
        GrilleTarifsDataGrid.CancelEdit(DataGridEditingUnit.Cell);
        GrilleTarifsDataGrid.CancelEdit(DataGridEditingUnit.Row);
    }

    private static CelluleGrilleViewModel? TrouverCelluleDepuisElement(DependencyObject? racine)
    {
        if (racine is null)
            return null;

        if (racine is ContentControl cc && cc.Content is CelluleGrilleViewModel directement)
            return directement;

        var total = VisualTreeHelper.GetChildrenCount(racine);
        for (int i = 0; i < total; i++)
        {
            var enfant = VisualTreeHelper.GetChild(racine, i);
            var trouve = TrouverCelluleDepuisElement(enfant);
            if (trouve is not null)
                return trouve;
        }

        return null;
    }
}
