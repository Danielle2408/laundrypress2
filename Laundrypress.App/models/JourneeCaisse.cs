namespace Laundrypress.App.Models;

public record JourneeCaisse(ResumeJournee Resume, IReadOnlyList<PaiementDetail> Paiements);
