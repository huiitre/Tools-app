using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.Bourse.Common.Application;

// Compte d'un autre ou inexistant : même réponse, l'existence n'est pas divulguée.
internal static class BourseErrors
{
    public static AppException AccountNotFound() =>
        AppException.NotFound("BOURSE_ACCOUNT_NOT_FOUND", "Compte introuvable.");

    public static AppException InstrumentNotFollowed() =>
        AppException.NotFound("BOURSE_INSTRUMENT_NOT_FOLLOWED", "Instrument introuvable dans votre liste.");

    public static AppException IsinUnknown(string isin) =>
        AppException.NotFound("BOURSE_ISIN_UNKNOWN", $"Aucun titre coté trouvé pour l'ISIN {isin}.");

    public static AppException MarketDataUnavailable() =>
        AppException.Unavailable("BOURSE_MARKET_DATA_UNAVAILABLE", "La source des cours est indisponible.");

    public static AppException BrokerUnsupported(string broker) =>
        AppException.Validation("BOURSE_BROKER_UNSUPPORTED", $"Courtier non pris en charge : {broker}.");
}
