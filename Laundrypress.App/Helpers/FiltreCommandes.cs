using Laundrypress.App.Models;
namespace Laundrypress.App.Helpers;
public static class FiltreCommandes
{
    public static EtatFiltreCommandes VersEtat(ParametreCommandesFiltre? filtre)=>new(filtre?.EnRetardSeulement??false,filtre?.Statut);
}
