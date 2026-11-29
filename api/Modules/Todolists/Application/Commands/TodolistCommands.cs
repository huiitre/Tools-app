namespace Tools.Api.Modules.Todolists.Application.Commands;

// Le propriétaire n'est jamais dans une commande : c'est l'appelant authentifié.
// Champ null = valeur par défaut à la création, inchangé à la modification.

public sealed record CreateTodolistCommand(
    string? Name,
    bool? Active,
    bool? Favorite,
    string? ColorHex,
    long? DisplayOrder);

public sealed record UpdateTodolistCommand(
    long TodolistId,
    string? Name,
    bool? Active,
    bool? Favorite,
    string? ColorHex,
    long? DisplayOrder);

public sealed record CreateTodoCommand(
    long TodolistId,
    string? Name,
    string? Description,
    long? DisplayOrder,
    string? Priority);

public sealed record UpdateTodoCommand(
    long TodolistId,
    long TodoId,
    string? Name,
    string? Description,
    bool? Completed,
    long? DisplayOrder,
    string? Priority);
