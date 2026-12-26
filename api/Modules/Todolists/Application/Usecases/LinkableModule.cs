using Tools.Api.Modules.Core.Security.Application.Ports;
using Tools.Api.Modules.Core.Security.Domain;

namespace Tools.Api.Modules.Todolists.Application.Usecases;

// Module à lier à une todolist : ouvert à l'utilisateur, et pas le module Todolist lui-même.
internal static class LinkableModule
{
    // Code vide : aucun module.
    public static ModuleCode? Resolve(string moduleCode, CurrentUser user)
    {
        if (string.IsNullOrWhiteSpace(moduleCode)) return null;

        var module = ModuleCodes.Parse(moduleCode.Trim());
        if (module is null or ModuleCode.Todolist || user.RoleIn(module.Value) is null) throw TodolistErrors.ModuleInvalid();

        return module;
    }
}
