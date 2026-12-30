using System.Text.Json.Nodes;
using Tools.Api.Modules.Core.Security.Domain;

namespace Tools.Api.Modules.Core.Settings.Domain;

// Un paramètre que l'appelant peut modifier : la portée qu'il modifie, sa valeur à cette portée et le rôle que cela exige.
public sealed record EditableSetting(SettingDefinition Definition, SettingScope Scope, JsonNode Value, RoleCode MinRole)
{
    // Un paramètre qui existe par personne se règle pour soi ; sinon, c'est la valeur du site. Null si l'appelant n'en a pas le droit.
    public static EditableSetting? For(SettingDefinition definition, IReadOnlyList<SettingValue> candidates, SettingAudience audience)
    {
        if (definition.AllowedScopes.Contains(SettingScope.User))
        {
            var own = SettingResolution.Resolve(definition, candidates, audience);
            return own.CanSetOwn ? new EditableSetting(definition, SettingScope.User, own.Value, definition.MinRole) : null;
        }

        if (!SettingResolution.CanAdminister(definition, audience)) return null;

        var global = SettingResolution.Resolve(definition, candidates, SettingAudience.None);
        return new EditableSetting(definition, SettingScope.Global, global.Value, definition.MinRoleToAdminister);
    }
}
