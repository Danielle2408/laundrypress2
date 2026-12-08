using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Laundrypress.App.Helpers;

namespace Laundrypress.App.Views;

public partial class ApercuPhotoWindow : Window
{
    public ApercuPhotoWindow(BitmapImage photo)
    {
        InitializeComponent(); Photo.Source = photo;
        Loaded += (_, _) => Animations.FadeIn(Photo, 200);
    }
    private void Fermer_Click(object sender, RoutedEventArgs e) => Close();
    private void Fenetre_KeyDown(object sender, KeyEventArgs e) { if (e.Key == Key.Escape) Close(); }
    private void Fenetre_MouseDown(object sender, MouseButtonEventArgs e) { if (e.ChangedButton == MouseButton.Left) Close(); }
}
