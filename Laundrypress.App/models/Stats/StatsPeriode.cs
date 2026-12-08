namespace Laundrypress.App.Models.Stats;
public sealed record StatsPeriode(PeriodeStats Periode, ResumePeriode Resume, IReadOnlyList<RecetteJour> Recettes, IReadOnlyList<TopService> TopServices, IReadOnlyList<TopClient> TopClients, IReadOnlyList<RepartitionStatut> RepartitionStatuts);
