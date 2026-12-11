using Tools.Api.Modules.Dofus.Items.Application.Views;

namespace Tools.Api.Modules.Dofus.Almanax.Application.Views;

// Un jour du calendrier : l'almanax et l'offrande demandée (objet Dofus 3 avec images et zones de farm).
public sealed record AlmanaxView(long Id, string Name, string Description, DateOnly Date, ItemView Item, long Quantity);
