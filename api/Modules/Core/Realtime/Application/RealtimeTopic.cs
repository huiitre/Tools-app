using Tools.Api.Modules.Core.Security.Domain;

namespace Tools.Api.Modules.Core.Realtime.Application;

// Sujet que le front suit tant qu'il en a besoin, sans couper sa connexion. Déclaré par le module qui publie dessus et réservé
// aux utilisateurs de ce module, à partir du rôle donné.
public sealed record RealtimeTopic(string Code, ModuleCode Module, RoleCode MinRole = RoleCode.ReadOnly);
