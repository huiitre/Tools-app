using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Core.Settings.Application.Services;
using Tools.Api.Modules.Core.Settings.Application.Views;

namespace Tools.Api.Modules.Core.Settings.Application.Usecases;

// Le module est connu à l'appel seulement : chaque paramètre est donc jugé sur le rôle détenu dans ce module.
public sealed class GetModuleSettingsUseCase(UseCaseAuthorizer authorizer, SettingReader settings) : SecuredUseCase(authorizer)
{
    public async Task<IReadOnlyList<ModuleSettingView>> Execute(string moduleCode)
    {
        var module = ModuleCodes.Parse(moduleCode) ?? throw AppException.NotFound("MODULE_NOT_FOUND", "Module introuvable.");

        return [.. (await settings.GetEditable(module)).Select(setting => new ModuleSettingView(
            setting.Definition.Code,
            setting.Definition.Section,
            setting.Definition.Label,
            setting.Definition.Description,
            setting.Definition.Kind,
            setting.Definition.Constraints,
            setting.Value,
            setting.MinRole.ToCode()))];
    }
}
