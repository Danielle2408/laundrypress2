namespace Laundrypress.App.Models;

public record ResultatRetrait(bool Succes, string Message, int PointsGagnes = 0, int NouveauSoldePoints = 0);
