namespace Laundrypress.App.Models;

public sealed record PeriodeStats(DateTime Debut, DateTime FinExclue);
public enum PresetPeriode { SeptJours, TrenteJours }
public sealed record ResultatPeriodeStats(bool Succes, PeriodeStats? Periode, string Message = "");
