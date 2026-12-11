using Tools.Api.Modules.Dofus.Breeds.Application.Views;
using Tools.Api.Modules.Dofus.Items.Application.Views;
using Tools.Api.Modules.Dofus.Jobs.Application.Views;

namespace Tools.Api.Modules.Dofus.Workshops.Application.Views;

public sealed record WorkshopView(
    long Id,
    string Name,
    bool Active,
    List<WorkshopTagView> Tags,
    List<WorkshopLinkView> Links,
    bool Pinned,
    List<BreedView> Breeds,
    List<JobView> Jobs,
    List<WorkshopItemView> Items);

// Atelier ouvert par son propriétaire ou par un autre utilisateur (lecture seule) : Owner le distingue.
public sealed record WorkshopDetailView(
    string Name,
    List<BreedView> Breeds,
    List<JobView> Jobs,
    List<WorkshopItemView> Items,
    List<WorkshopLinkView> Links,
    bool Owner);

public sealed record WorkshopTagView(long Id, string Name, string Color);

// Source : DOFUSBOOK ou CUSTOM.
public sealed record WorkshopLinkView(long Id, string Source, string Url, string Label);

// Item.Quantity = Quantity : nombre d'exemplaires à fabriquer.
public sealed record WorkshopItemView(
    long Id,
    long WorkshopId,
    ItemView Item,
    long Quantity,
    List<WorkshopIngredientView> Ingredients);

// Item.Quantity = quantité pour un craft du parent ; QuantityRequired = pour tout l'objet d'atelier.
public sealed record WorkshopIngredientView(
    long Id,
    long WorkshopItemId,
    ItemView Item,
    long? ParentIngredientId,
    long QuantityObtained,
    long QuantityRequired);
