using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.EliteDangerous.Exobiology.Domain;

// Une espèce vendue (ligne de SellOrganicData), montants réels. Non reliée aux prélèvements.
public sealed record ExobioSale(
    DateTime SoldAt,
    long MarketId,
    string? StationName,
    int LineIndex,
    OrganicSpecies Species,
    long Value,
    long Bonus)
{
    public static ExobioSale Create(
        DateTime soldAt, long marketId, string? stationName, int lineIndex, OrganicSpecies species,
        long value, long bonus)
    {
        if (lineIndex < 0) throw AppException.Validation("EXOBIO_LINE_INDEX_INVALID", "Le numéro de ligne de la vente ne peut pas être négatif.");
        if (value < 0 || bonus < 0) throw AppException.Validation("EXOBIO_AMOUNT_INVALID", "Les montants d'une vente ne peuvent pas être négatifs.");

        return new ExobioSale(soldAt, marketId, stationName, lineIndex, species, value, bonus);
    }
}
