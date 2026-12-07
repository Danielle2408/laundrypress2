using System.Windows.Media;

namespace Laundrypress.App.ViewModels;

/// <summary>
/// Représente une entrée du menu latéral principal.
/// </summary>
public class EntreeMenu : ViewModelBase
{
    private bool _estActif;

    public EntreeMenu(string nomEcran, string libelle, Geometry? icone)
    {
        NomEcran = nomEcran;
        Libelle = libelle;
        Icone = icone;
    }

    public string NomEcran { get; }

    public string Libelle { get; }

    public Geometry? Icone { get; }

    /// <summary>
    /// Indique si cet écran est actuellement affiché pour le surligner dans le menu.
    /// </summary>
    public bool EstActif
    {
        get => _estActif;
        set => SetProperty(ref _estActif, value);
    }
}
