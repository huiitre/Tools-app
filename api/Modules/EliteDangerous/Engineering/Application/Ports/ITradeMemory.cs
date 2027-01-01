using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;

// Derniers échanges montrés, pour que la liste ne change pas pendant que le commandant la suit chez le courtier.
public interface ITradeMemory
{
    AnnouncedTrades? Find(ShoppingView view);

    void Save(ShoppingView view, AnnouncedTrades announced);
}

// Liste de courses affichée. ShipId et BuildId absents : toute la wishlist.
public sealed record ShoppingView(long UserId, string CommanderFid, int? ShipId, long? BuildId);
