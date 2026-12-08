namespace Laundrypress.App.Models.Stats;
public sealed record ResumeDuJourStats(DateTime Jour, int Depots, int Retraits, decimal? Recette, int Retards, int PretsNonRetires, decimal? ImpayesMontant, int ImpayesNombre);
