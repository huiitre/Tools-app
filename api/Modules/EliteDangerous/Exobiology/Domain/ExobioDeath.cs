using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.EliteDangerous.Exobiology.Domain;

// Une mort du commandant et les analyses non vendues perdues à ce moment.
public sealed record ExobioDeath(DateTime DiedAt, int LostCount, long LostExpectedValue)
{
    public static ExobioDeath Create(DateTime diedAt, int lostCount, long lostExpectedValue)
    {
        if (lostCount < 0 || lostExpectedValue < 0) throw AppException.Validation("EXOBIO_AMOUNT_INVALID", "La perte à la mort ne peut pas être négative.");

        return new ExobioDeath(diedAt, lostCount, lostExpectedValue);
    }
}
