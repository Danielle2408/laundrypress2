namespace Laundrypress.App.Helpers;
public enum NiveauRetards { Calme, Alerte }
public static class EtatRetards
{
    public static (NiveauRetards Etat,bool Pulse,string Libelle) Evaluer(int nombreRetards)
    {
        var nombre=Math.Max(0,nombreRetards);return (nombre>0?NiveauRetards.Alerte:NiveauRetards.Calme,nombre>0,nombre==0?"Aucun retard":$"{nombre} commande(s) en retard");
    }
}
