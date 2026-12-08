using System.Windows;
using Laundrypress.App.Controls;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;

namespace Laundrypress.Tests;

public class GraphiqueBarresTests
{
    [Fact]
    public void MiseEnPage_GereUneTrentaineDeBarresVideEtValeursNullesSurSta()
    {
        var reussi=ThreadSta.ExecuterEnStaSynchrone(() =>
        {
            WpfTestResources.Initialiser();
            var graphique=new GraphiqueBarres{Donnees=[new("29/11",100,true,"Recette") ]};
            graphique.Measure(new Size(800,300));graphique.Arrange(new Rect(0,0,800,300));graphique.UpdateLayout();
            graphique.Donnees=Enumerable.Range(0,30).Select(i=>new DonneeGraphique(i.ToString(),i*100,false,"Tooltip")).ToArray();graphique.UpdateLayout();
            graphique.Donnees=[];graphique.UpdateLayout();
            graphique.Donnees=Enumerable.Range(0,5).Select(i=>new DonneeGraphique(i.ToString(),0,false,"Tooltip")).ToArray();graphique.UpdateLayout();
            var compteur=new CompteurAnime{Mode=ModeCompteur.Entier,Valeur=1234};compteur.Measure(new Size(200,40));compteur.Arrange(new Rect(0,0,200,40));compteur.UpdateLayout();compteur.Valeur=2345;compteur.UpdateLayout();
            return double.IsFinite(graphique.ActualWidth)&&compteur.Mode==ModeCompteur.Entier&&compteur.Valeur==2345;
        });
        Assert.True(reussi);
    }
}
