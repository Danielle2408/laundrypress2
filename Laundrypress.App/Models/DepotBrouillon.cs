using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Laundrypress.App.Services;

namespace Laundrypress.App.Models;

/// <summary>État métier de la création de commande, conservé entre les navigations.</summary>
public sealed class DepotBrouillon : INotifyPropertyChanged
{
    public const int NombreLignesMaximum = 50;
    public const string MessageMaximumLignes = "Maximum 50 lignes par commande";
    private int? _clientId;
    private string _clientNom = string.Empty;
    private string _clientTelephone = string.Empty;
    private int _clientPoints;
    private bool _clientAccepteWhatsApp;
    private bool _urgent;
    private bool _utiliserPointsFidelite;
    private string _remarque = string.Empty;

    public event PropertyChangedEventHandler? PropertyChanged;
    public ObservableCollection<LigneBrouillon> Lignes { get; } = [];
    public int? ClientId { get => _clientId; private set => Definir(ref _clientId, value); }
    public string ClientNom { get => _clientNom; private set => Definir(ref _clientNom, value); }
    public string ClientTelephone { get => _clientTelephone; private set => Definir(ref _clientTelephone, value); }
    public int ClientPoints { get => _clientPoints; private set => Definir(ref _clientPoints, value); }
    public bool ClientAccepteWhatsApp { get => _clientAccepteWhatsApp; private set => Definir(ref _clientAccepteWhatsApp, value); }
    public bool Urgent { get => _urgent; set => Definir(ref _urgent, value); }
    public bool UtiliserPointsFidelite { get => _utiliserPointsFidelite; private set => Definir(ref _utiliserPointsFidelite, value); }
    public string Remarque
    {
        get => _remarque;
        set => Definir(ref _remarque, (value ?? string.Empty).Trim()[..Math.Min((value ?? string.Empty).Trim().Length, 250)]);
    }
    public int EtapeMaximaleAtteignable => ClientId is null ? 0 : Lignes.Count == 0 ? 1 : 2;
    public bool PeutValider => ClientId.HasValue && Lignes.Count > 0;
    public decimal MontantBrut => CalculerBrut();

    public DepotBrouillon() => Lignes.CollectionChanged += (_, _) => NotifierEtat();

    public void ChoisirClient(Client client)
    {
        ArgumentNullException.ThrowIfNull(client);
        ClientId = client.Id;
        ClientNom = client.Nom;
        ClientTelephone = client.Telephone;
        ClientPoints = client.PointsFidelite;
        ClientAccepteWhatsApp = client.AccepteWhatsApp;
        UtiliserPointsFidelite = false;
        NotifierEtat();
    }

    public ResultatOperation AjouterLigne(LigneBrouillon ligne)
    {
        ArgumentNullException.ThrowIfNull(ligne);
        if (ligne.Quantite is < 1 or > 999)
            return new ResultatOperation(false, "La quantité doit être comprise entre 1 et 999.");
        if (Lignes.Count >= NombreLignesMaximum)
            return new ResultatOperation(false, MessageMaximumLignes);
        Lignes.Add(ligne);
        return new ResultatOperation(true, "Article ajouté");
    }

    public bool RetirerLigne(int index)
    {
        if (index < 0 || index >= Lignes.Count) return false;
        Lignes.RemoveAt(index);
        return true;
    }

    public void Reinitialiser()
    {
        ClientId = null; ClientNom = string.Empty; ClientTelephone = string.Empty; ClientPoints = 0; ClientAccepteWhatsApp = false;
        Lignes.Clear(); Urgent = false; UtiliserPointsFidelite = false; Remarque = string.Empty;
        NotifierEtat();
    }

    public bool DefinirFidelite(bool utiliser, int seuilPoints)
    {
        UtiliserPointsFidelite = utiliser && ClientId.HasValue && ClientPoints >= Math.Max(0, seuilPoints);
        return UtiliserPointsFidelite;
    }

    public decimal CalculerBrut() => Lignes.Sum(l => l.SousTotal);

    public IReadOnlyList<LigneBrouillon> Repricer(Func<int, int, decimal?> prixPourDepot)
    {
        ArgumentNullException.ThrowIfNull(prixPourDepot);
        var retirees = new List<LigneBrouillon>();
        foreach (var ligne in Lignes.ToArray())
        {
            var prix = prixPourDepot(ligne.ServiceId, ligne.TypeVetementId);
            if (prix is null) { Lignes.Remove(ligne); retirees.Add(ligne); }
            else ligne.PrixUnitaire = prix.Value;
        }
        NotifierEtat();
        return retirees;
    }

    public NouvelleCommande VersNouvelleCommande() => new()
    {
        ClientId = ClientId ?? 0,
        Urgent = Urgent,
        UtiliserPointsFidelite = UtiliserPointsFidelite,
        RemisePourcent = 0m,
        Remarque = Remarque,
        Lignes = Lignes.Select(l => new NouvelleLigne
        {
            TypeVetementId = l.TypeVetementId, ServiceId = l.ServiceId, Quantite = l.Quantite,
            Couleur = l.Couleur, Remarque = l.Remarque, Photo = l.Photo is null ? null : (byte[])l.Photo.Clone(),
            PrixUnitaire = l.PrixUnitaire, LibellePersonnalise = l.LibellePersonnalise
        }).ToList()
    };

    private void NotifierEtat()
    {
        OnPropertyChanged(nameof(EtapeMaximaleAtteignable));
        OnPropertyChanged(nameof(PeutValider));
        OnPropertyChanged(nameof(MontantBrut));
    }

    private void Definir<T>(ref T champ, T valeur, [CallerMemberName] string? nom = null)
    {
        if (EqualityComparer<T>.Default.Equals(champ, valeur)) return;
        champ = valeur;
        OnPropertyChanged(nom);
        NotifierEtat();
    }

    private void OnPropertyChanged([CallerMemberName] string? nom = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
}
