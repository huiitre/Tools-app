using System.Text.Json.Nodes;
using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Core.Settings.Application.Ports;
using Tools.Api.Modules.Core.Settings.Application.Services;
using Tools.Api.Modules.Core.Settings.Domain;

namespace Tools.Api.Modules.Core.Settings.Application.Usecases;

public sealed class UpdateModuleSettingsUseCase(
    UseCaseAuthorizer authorizer,
    SettingReader settings,
    ISettingValueRepository settingValueRepository
) : SecuredUseCase(authorizer)
{
    // Tout est vérifié avant la première écriture : une valeur refusée n'enregistre rien.
    public async Task Execute(string moduleCode, IReadOnlyDictionary<string, JsonNode?> values)
    {
        var module = ModuleCodes.Parse(moduleCode) ?? throw AppException.NotFound("MODULE_NOT_FOUND", "Module introuvable.");
        var editable = (await settings.GetEditable(module)).ToDictionary(setting => setting.Definition.Code);

        foreach (var (code, value) in values)
        {
            if (!editable.TryGetValue(code, out var setting))
                throw AppException.Forbidden("SETTING_NOT_EDITABLE", "Vous ne pouvez pas modifier ce paramètre.");
            if (!setting.Definition.Accepts(value))
                throw AppException.Validation("SETTING_VALUE_INVALID", $"« {setting.Definition.Label} » : valeur non acceptée.");
        }

        foreach (var (code, value) in values)
        {
            if (editable[code].Scope == SettingScope.User) await settingValueRepository.SaveForUserAsync(code, CurrentUser.UserId, value!);
            else await settingValueRepository.SaveGlobalAsync(code, CurrentUser.UserId, value!);
        }
    }
}
