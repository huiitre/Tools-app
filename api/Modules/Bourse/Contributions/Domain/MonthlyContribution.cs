using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.Bourse.Contributions.Domain;

// Somme qu'un utilisateur prévoit de placer chaque mois sur un instrument.
public sealed record MonthlyContribution(long InstrumentId, decimal Amount)
{
    public const int MaxLines = 10;
    private const decimal MaxAmount = 1_000_000m;

    public static void Validate(IReadOnlyList<MonthlyContribution> contributions)
    {
        if (contributions.Count > MaxLines)
            throw AppException.Validation("BOURSE_CONTRIBUTION_TOO_MANY", $"{MaxLines} versements mensuels au plus.");
        if (contributions.Any(c => c.Amount <= 0 || c.Amount > MaxAmount))
            throw AppException.Validation("BOURSE_CONTRIBUTION_AMOUNT_INVALID", "Chaque versement mensuel doit être positif.");
        if (contributions.Select(c => c.InstrumentId).Distinct().Count() != contributions.Count)
            throw AppException.Validation("BOURSE_CONTRIBUTION_DUPLICATE", "Un seul versement mensuel par titre.");
    }
}
