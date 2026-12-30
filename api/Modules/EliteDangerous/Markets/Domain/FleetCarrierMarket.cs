namespace Tools.Api.Modules.EliteDangerous.Markets.Domain;

// Le jeu réserve une plage d'identifiants aux fleet carriers, escadrons compris. Le type manque souvent dans les messages, et
// les carriers d'escadron n'ont pas d'indicatif « ABC-123 » : l'identifiant est le seul critère sûr.
public static class FleetCarrierMarket
{
    private const long FirstId = 3_700_000_000;
    private const long LastId = 3_799_999_999;

    public static bool Is(long marketId) => marketId is >= FirstId and <= LastId;
}
