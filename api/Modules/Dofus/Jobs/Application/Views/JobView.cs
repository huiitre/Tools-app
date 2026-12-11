namespace Tools.Api.Modules.Dofus.Jobs.Application.Views;

// IconUrl : null si le métier n'a pas d'icône.
public sealed record JobView(long Id, string Name, string? IconUrl);
