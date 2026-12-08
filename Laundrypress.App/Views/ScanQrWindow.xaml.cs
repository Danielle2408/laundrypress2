using System.Windows;
using System.IO;
using Microsoft.Win32;
using Laundrypress.App.Services.Scan;
using Laundrypress.App.ViewModels;

namespace Laundrypress.App.Views;

public partial class ScanQrWindow : Window
{
    private readonly ScanQrViewModel _viewModel;
    private bool _fermeture;
    private bool _activationInitiale;

    public ScanQrWindow(ScanQrViewModel? viewModel = null)
    {
        InitializeComponent();
        _viewModel = viewModel ?? new ScanQrViewModel(new ScannerCameraOpenCv(), App.SecretQr, new DecodeurQrImage());
        DataContext = _viewModel;
        _viewModel.TicketValide += TicketValide;
        Deactivated += async (_, _) => await _viewModel.ArreterAsync();
        Activated += async (_, _) => { if (!_activationInitiale) { _activationInitiale = true; return; } if (!_fermeture && !_viewModel.EnCours) await _viewModel.DemarrerAsync(); };
        Closed += async (_, _) => await LibererAsync();
        PreviewKeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape) Close(); };
    }

    public string? Ticket { get; private set; }
    private void TicketValide(object? sender, string ticket) { Ticket = ticket; DialogResult = true; }
    private void Fermer_Click(object sender, RoutedEventArgs e) => Close();
    private async void Camera_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (DataContext is ScanQrViewModel vm && e.AddedItems.Count > 0 && e.AddedItems[0] is int i && i != vm.CameraIndex)
            await vm.ChoisirCameraAsync(i);
    }

    private async void Importer_Click(object sender, RoutedEventArgs e)
    {
        var dialogue = new OpenFileDialog { Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.tif", Title = "Importer une image de facture" };
        if (dialogue.ShowDialog(this) == true)
            await _viewModel.ImporterAsync(await File.ReadAllBytesAsync(dialogue.FileName));
    }

    private async Task LibererAsync()
    {
        if (_fermeture) return;
        _fermeture = true;
        _viewModel.TicketValide -= TicketValide;
        await _viewModel.DisposeAsync();
    }
}
