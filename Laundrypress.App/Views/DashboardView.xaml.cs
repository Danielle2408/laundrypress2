using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Collections.Generic;
using Laundrypress.App.Helpers;
using Laundrypress.App.ViewModels;

namespace Laundrypress.App.Views;

public partial class DashboardView:UserControl
{
    private readonly DashboardViewModel _viewModel;
    private readonly HashSet<CarteDashboardItem> _cartesObservees=[];
    private readonly HashSet<CommandePrioritaireItem> _lignesObservees=[];
    public DashboardView()
    {
        InitializeComponent();_viewModel=new DashboardViewModel();DataContext=_viewModel;
        Loaded+=VueChargee;Unloaded+=VueDechargee;
        _viewModel.Cartes.CollectionChanged+=CartesChangees;
        _viewModel.CommandesPrioritaires.CollectionChanged+=CommandesChangees;
    }
    private async void VueChargee(object sender,RoutedEventArgs e)
    {
        Journal.Info("Dashboard chargé");
        Animations.FadeIn(Entete,300);Animations.SlideIn(Entete,14,300);
        _viewModel.Activer();SynchroniserPulse();
        await Task.Delay(60);
        if(!IsLoaded)return;
        Animations.FadeIn(ListeCartes,300);Animations.SlideIn(ListeCartes,12,300);
        await Task.Delay(60);
        if(IsLoaded){Animations.FadeIn(ListePriorite,300);Animations.SlideIn(ListePriorite,12,300);}
    }
    private void VueDechargee(object sender,RoutedEventArgs e)
    {
        _viewModel.Desactiver();ArreterPulsations();
    }
    private void CartesChangees(object? sender,NotifyCollectionChangedEventArgs e)
    {
        foreach(var ancienne in _cartesObservees.Where(x=>!_viewModel.Cartes.Contains(x)).ToArray()){ancienne.AlerteChangee-=AlerteChangee;_cartesObservees.Remove(ancienne);}
        foreach(var carte in _viewModel.Cartes)if(_cartesObservees.Add(carte))carte.AlerteChangee+=AlerteChangee;
        Dispatcher.BeginInvoke(SynchroniserPulse);
    }
    private void AlerteChangee(object? sender,bool e)=>Dispatcher.BeginInvoke(SynchroniserPulse);
    private void CommandesChangees(object? sender,NotifyCollectionChangedEventArgs e)
    {
        foreach(var ancienne in _lignesObservees.Where(x=>!_viewModel.CommandesPrioritaires.Contains(x)).ToArray()){ancienne.PropertyChanged-=LigneChangee;_lignesObservees.Remove(ancienne);}
        foreach(var ligne in _viewModel.CommandesPrioritaires)if(_lignesObservees.Add(ligne))ligne.PropertyChanged+=LigneChangee;
        Dispatcher.BeginInvoke(SynchroniserPulse);
    }
    private void LigneChangee(object? sender,System.ComponentModel.PropertyChangedEventArgs e)=>Dispatcher.BeginInvoke(SynchroniserPulse);
    private void SynchroniserPulse()
    {
        var carte=TrouverTag<FrameworkElement>(ListeCartes,"Retards");
        var item=_viewModel.Cartes.FirstOrDefault(c=>c.Cle=="Retards");
        if(carte is null)return;
        if(item?.Alerte==true)Animations.Pulse(carte);else ArreterPulse(carte);
        foreach(var badge in Descendants<FrameworkElement>(ListeCartes).Where(x=>Equals(x.Tag,"BadgeRetard")))
        {
            if(badge.DataContext is CommandePrioritaireItem ligne&&ligne.EnRetard)Animations.Pulse(badge);else ArreterPulse(badge);
        }
    }
    private void ArreterPulsations()
    {
        foreach(var element in Descendants<FrameworkElement>(ListeCartes).Where(x=>Equals(x.Tag,"Retards")||Equals(x.Tag,"BadgeRetard")))ArreterPulse(element);
    }
    private static void ArreterPulse(UIElement element)
    {
        if(element.RenderTransform is ScaleTransform scale)
        {
            scale.BeginAnimation(ScaleTransform.ScaleXProperty,null);scale.BeginAnimation(ScaleTransform.ScaleYProperty,null);scale.ScaleX=1;scale.ScaleY=1;
        }
    }
    private static T? TrouverTag<T>(DependencyObject parent,string tag) where T:FrameworkElement=>Descendants<T>(parent).FirstOrDefault(x=>Equals(x.Tag,tag));
    private static IEnumerable<T> Descendants<T>(DependencyObject parent) where T:DependencyObject
    {
        for(var i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++)
        {
            var enfant=VisualTreeHelper.GetChild(parent,i);if(enfant is T t)yield return t;
            foreach(var descendant in Descendants<T>(enfant))yield return descendant;
        }
    }
}
