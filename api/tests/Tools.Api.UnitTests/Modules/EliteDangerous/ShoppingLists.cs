using Tools.Api.Modules.EliteDangerous.Commanders.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Infrastructure;

namespace Tools.Api.UnitTests.Modules.EliteDangerous;

// Liste de courses complète, échanges calculés par le vrai solveur.
internal static class ShoppingLists
{
    public static ShoppingList Of(CommanderState state, IReadOnlyList<WishlistLine> wishlist, IReadOnlyList<CraftWish> wishes, int? shipId,
        ShoppingReferences references, long? buildId = null)
    {
        var needs = ShoppingNeeds.Of(state, wishlist, wishes, shipId, references, buildId);
        return needs.With(new OrToolsTradePlanner().Plan(needs.Problem));
    }
}
