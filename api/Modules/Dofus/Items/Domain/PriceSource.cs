using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.Dofus.Items.Domain;

// MANUAL : prix saisi par l'utilisateur, à son nom. CAPTURE : prix moyen capturé par le sniffer, au nom du compte de capture.
public enum PriceSource { MANUAL, CAPTURE }

public static class PriceSources
{
    // Compte technique qui porte les prix capturés, pour ne jamais écraser un prix saisi à la main.
    public const string CaptureAccountEmail = "tech@huiitre.fr";

    public static PriceSource Parse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return PriceSource.MANUAL;
        return value.Trim().ToUpperInvariant() switch
        {
            "MANUAL" => PriceSource.MANUAL,
            "CAPTURE" => PriceSource.CAPTURE,
            _ => throw AppException.Validation("PRICE_SOURCE_INVALID", $"Source de prix inconnue : {value} (valeurs acceptées : manual, capture)"),
        };
    }
}
