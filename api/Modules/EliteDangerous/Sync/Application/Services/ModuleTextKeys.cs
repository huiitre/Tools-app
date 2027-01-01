using Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;

namespace Tools.Api.Modules.EliteDangerous.Sync.Application.Services;

// Clé du nom de chaque module, par FdevId : son symbole, que le journal cite avec son nom traduit.
// Une variante du même symbole a un autre nom, donc sa propre clé (« symbole#fdevId ») ; la version de base passe d'abord.
public static class ModuleTextKeys
{
    public static Dictionary<long, string> Of(IEnumerable<EliteModule> modules) =>
        modules.GroupBy(module => module.Symbol)
            .SelectMany(group => group
                .OrderBy(module => module.Category == "mercgear").ThenBy(module => module.FdevId)
                .Select((module, rank) => (module.FdevId, Key: rank == 0 ? module.Symbol : $"{module.Symbol}#{module.FdevId}")))
            .ToDictionary(entry => entry.FdevId, entry => entry.Key);
}
