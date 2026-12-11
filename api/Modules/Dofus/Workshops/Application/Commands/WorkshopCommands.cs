namespace Tools.Api.Modules.Dofus.Workshops.Application.Commands;

public sealed record CreateWorkshopCommand(int GameVersionId, string? Name);

// Active et Pinned : null = inchangé.
public sealed record UpdateWorkshopCommand(long WorkshopId, string? Name, bool? Active, bool? Pinned);

public sealed record CreateWorkshopTagCommand(int GameVersionId, string? Name, string? Color);

public sealed record UpdateWorkshopTagCommand(long TagId, string? Name, string? Color);

// Copie d'un atelier : nom, classes, métiers, tags et liens choisis par l'utilisateur ; Label vide = celui déduit de l'URL.
public sealed record ImportWorkshopCommand(
    long SourceWorkshopId,
    int GameVersionId,
    string? Name,
    IReadOnlyCollection<long> BreedIds,
    IReadOnlyCollection<long> JobIds,
    IReadOnlyCollection<long> TagIds,
    IReadOnlyList<ImportWorkshopLink> Links);

public sealed record ImportWorkshopLink(string? Source, string? Url, string? Label);
