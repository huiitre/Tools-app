using Tools.Api.Modules.Dofus.Items.Application.Views;

namespace Tools.Api.Modules.Dofus.Catalogue.Application.Views;

// Colonne du tableau du catalogue ; Size, MinSize, MaxSize en pixels.
public sealed record CatalogueColumnView(
    string Key,
    string Label,
    string Description,
    bool Visible,
    bool UserToggle,
    bool Sortable,
    int Size,
    int MinSize,
    int MaxSize);

// PreviousPage, NextPage, LastPage : null quand la page n'existe pas (LastPage aussi sur la dernière page).
public sealed record CatalogueSearchView(
    List<CatalogueColumnView> Columns,
    List<ItemView> Items,
    int Page,
    int PageSize,
    long Total,
    int? PreviousPage,
    int? NextPage,
    int? LastPage);

// Sort : clé d'une colonne triable, sinon tri par id.
public sealed record CatalogueSearchQuery(string? Q, int Page, int PageSize, string? Sort, bool Descending);
