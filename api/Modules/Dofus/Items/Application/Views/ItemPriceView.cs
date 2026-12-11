namespace Tools.Api.Modules.Dofus.Items.Application.Views;

// Prix d'un objet sur un serveur : 0 = inconnu. Prix de craft à 0 pour un objet sans recette.
public sealed record ItemPriceView(
    long ItemId,
    long[]? ParentItemIds,
    long UserPrice,
    long CommunityAveragePrice,
    long LastUpdatedPrice,
    long CraftUserPrice,
    long CraftCommunityPrice,
    long CraftLastPrice,
    long CraftCalculatedPrice,
    DateTime? UserPriceCreatedAt,
    DateTime? CommunityAveragePriceCreatedAt,
    DateTime? LastUpdatedPriceCreatedAt);

// Un prix envoyé par le front (saisie ou capture) ; un prix moyen capturé peut être décimal.
public sealed record ItemPriceUpdate(long? ItemId, double? Price);
