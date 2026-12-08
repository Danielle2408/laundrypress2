namespace Laundrypress.App.Models.Stats;
public sealed record TopClient(int ClientId, string Nom, string Telephone, int NombreCommandes, decimal TotalFacture);
