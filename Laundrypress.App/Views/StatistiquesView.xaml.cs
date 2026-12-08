using System.Windows;
using System.Windows.Controls;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.ViewModels;

namespace Laundrypress.App.Views;

public partial class StatistiquesView : UserControl
{
    private readonly StatistiquesViewModel _vm;
    public StatistiquesView()
    {
        InitializeComponent();_vm=new StatistiquesViewModel();DataContext=_vm;
        Loaded+=async(_,_)=>{Animations.FadeIn(ConteneurPrincipal);await _vm.ChargerAsync();};
    }
    private async void SeptJours_Checked(object sender,RoutedEventArgs e){if(IsLoaded){Personnalisee(false);await _vm.ChargerAsync(PresetPeriode.SeptJours);}}
    private async void TrenteJours_Checked(object sender,RoutedEventArgs e){if(IsLoaded){Personnalisee(false);await _vm.ChargerAsync(PresetPeriode.TrenteJours);}}
    private void Personnalisee_Checked(object sender,RoutedEventArgs e){if(IsLoaded)Personnalisee(true);}
    private void Personnalisee(bool visible){var v=visible?Visibility.Visible:Visibility.Collapsed;DateDebut.Visibility=v;DateFin.Visibility=v;Appliquer.Visibility=v;if(visible){DateDebut.SelectedDate=_vm.Debut;DateFin.SelectedDate=_vm.Fin;DateDebut.DisplayDateEnd=DateTime.Today;DateFin.DisplayDateEnd=DateTime.Today;}}
    private void DateChangee(object sender,SelectionChangedEventArgs e){if(DateDebut?.SelectedDate is { } d)_vm.Debut=d;if(DateFin?.SelectedDate is { } f)_vm.Fin=f;}
    private async void Appliquer_Click(object sender,RoutedEventArgs e)=>await _vm.AppliquerPersonnaliseeAsync();
}
