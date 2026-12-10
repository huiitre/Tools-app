namespace Tools.Api.Modules.Dofus.Workshops.Application.Commands;

public sealed record CreateWorkshopCommand(int GameVersionId, string? Name);

// Active et Pinned : null = inchangé.
public sealed record UpdateWorkshopCommand(long WorkshopId, string? Name, bool? Active, bool? Pinned);

public sealed record CreateWorkshopTagCommand(int GameVersionId, string? Name, string? Color);

public sealed record UpdateWorkshopTagCommand(long TagId, string? Name, string? Color);
