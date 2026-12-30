using System.Text.Json.Nodes;

namespace Tools.Api.Modules.Core.Settings.Application.Views;

// `MinRole` : rôle exigé dans le module, qui dit à l'écran dans quel bloc ranger le paramètre.
public sealed record ModuleSettingView(
    string Code,
    string Section,
    string Label,
    string Description,
    string Kind,
    IReadOnlyDictionary<string, object?> Constraints,
    JsonNode Value,
    string MinRole);
